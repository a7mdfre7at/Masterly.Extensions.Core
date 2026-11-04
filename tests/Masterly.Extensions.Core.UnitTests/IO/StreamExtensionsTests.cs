using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.IO;

public sealed class StreamExtensionsTests
{
    [Fact]
    public async Task ReadAllTextAsync_WhenStreamHoldsUtf8_ShouldReadItByDefault()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes("مرحبا, world"));

        // Act
        string result = await stream.ReadAllTextAsync();

        // Assert
        result.Should().Be("مرحبا, world");
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenStreamIsPositioned_ShouldReadFromTheCurrentPosition()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes("skip:keep"));
        stream.Position = 5;

        // Act
        string result = await stream.ReadAllTextAsync();

        // Assert
        result.Should().Be("keep");
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenFinished_ShouldLeaveTheStreamOpen()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes("body"));

        // Act
        await stream.ReadAllTextAsync();

        // Assert
        stream.CanRead.Should().BeTrue();
        stream.Position.Should().Be(stream.Length);
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenStreamStartsWithAUtf16ByteOrderMark_ShouldDetectTheEncoding()
    {
        // Arrange
        byte[] bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("héllo")).ToArray();
        using MemoryStream stream = new MemoryStream(bytes);

        // Act
        string result = await stream.ReadAllTextAsync();

        // Assert
        result.Should().Be("héllo");
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenStreamStartsWithAUtf8ByteOrderMark_ShouldNotIncludeIt()
    {
        // Arrange
        byte[] bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("text")).ToArray();
        using MemoryStream stream = new MemoryStream(bytes);

        // Act
        string result = await stream.ReadAllTextAsync();

        // Assert
        result.Should().Be("text");
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenEncodingIsGivenAndThereIsNoByteOrderMark_ShouldUseIt()
    {
        // Arrange
        Encoding latin1 = Encoding.GetEncoding("ISO-8859-1");
        using MemoryStream stream = new MemoryStream(new byte[] { 0x63, 0x61, 0x66, 0xE9 });

        // Act
        string result = await stream.ReadAllTextAsync(latin1);

        // Assert
        result.Should().Be("café");
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenStreamIsEmpty_ShouldReturnAnEmptyString()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream();

        // Act
        string result = await stream.ReadAllTextAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenTokenIsCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes("body"));
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Func<Task> act = () => stream.ReadAllTextAsync(cancellationToken: cancelled);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenTokenIsCancelledWhileTheStreamStalls_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using StallingStream stream = new StallingStream(Encoding.UTF8.GetBytes("partial"));
        using CancellationTokenSource cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        // Act
        Func<Task> act = () => stream
            .ReadAllTextAsync(cancellationToken: cancellation.Token)
            .WithTimeout(TimeSpan.FromSeconds(10));

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ReadAllTextAsync_WhenTextIsLargerThanOneBuffer_ShouldReadEverything()
    {
        // Arrange
        string text = new string('x', 10_000) + "end";
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        // Act
        string result = await stream.ReadAllTextAsync();

        // Assert
        result.Should().Be(text);
    }

    [Fact]
    public void ReadAllTextAsync_WhenStreamIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Stream stream = null!;

        // Act
        Action act = () => stream.ReadAllTextAsync();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("stream");
    }

    [Fact]
    public async Task ToByteArrayAsync_WhenStreamIsPositioned_ShouldReturnTheRemainingBytes()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream(new byte[] { 1, 2, 3, 4, 5 });
        stream.Position = 2;

        // Act
        byte[] result = await stream.ToByteArrayAsync();

        // Assert
        result.Should().Equal(3, 4, 5);
    }

    [Fact]
    public async Task ToByteArrayAsync_WhenFinished_ShouldLeaveTheStreamOpen()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream(new byte[] { 1, 2 });

        // Act
        await stream.ToByteArrayAsync();

        // Assert
        stream.CanRead.Should().BeTrue();
    }

    [Fact]
    public async Task ToByteArrayAsync_WhenStreamIsEmpty_ShouldReturnAnEmptyArray()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream();

        // Act
        byte[] result = await stream.ToByteArrayAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task ToByteArrayAsync_WhenStreamIsLargerThanOneBuffer_ShouldReadEverything()
    {
        // Arrange
        byte[] bytes = Enumerable.Range(0, 100_000).Select(index => (byte)index).ToArray();
        using MemoryStream stream = new MemoryStream(bytes);

        // Act
        byte[] result = await stream.ToByteArrayAsync();

        // Assert
        result.Should().Equal(bytes);
    }

    [Fact]
    public async Task ToByteArrayAsync_WhenTokenIsCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using MemoryStream stream = new MemoryStream(new byte[] { 1, 2 });
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Func<Task> act = () => stream.ToByteArrayAsync(cancelled);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void ToByteArrayAsync_WhenStreamIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Stream stream = null!;

        // Act
        Action act = () => stream.ToByteArrayAsync();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("stream");
    }

    /// <summary>
    /// Returns its first chunk, then never returns more data until the read is cancelled.
    /// </summary>
    private sealed class StallingStream : Stream
    {
        private readonly byte[] _firstChunk;
        private bool _firstChunkSent;

        public StallingStream(byte[] firstChunk)
        {
            _firstChunk = firstChunk;
        }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            if (!_firstChunkSent)
            {
                _firstChunkSent = true;
                _firstChunk.CopyTo(buffer);
                return _firstChunk.Length;
            }

            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }
    }
}
