using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.IO;

public sealed class TextReaderExtensionsTests
{
    [Fact]
    public void GetEnumerator_WhenTextHasUnixLineEndings_ShouldYieldLinesWithoutTerminators()
    {
        // Arrange
        using StringReader reader = new StringReader("first\nsecond\nthird");

        // Act
        List<string> lines = ReadWithForeach(reader);

        // Assert
        lines.ShouldBe(new[] { "first", "second", "third" });
    }

    [Fact]
    public void GetEnumerator_WhenTextHasWindowsLineEndings_ShouldYieldLinesWithoutTerminators()
    {
        // Arrange
        using StringReader reader = new StringReader("first\r\nsecond\r\n");

        // Act
        List<string> lines = ReadWithForeach(reader);

        // Assert
        lines.ShouldBe(new[] { "first", "second" });
    }

    [Fact]
    public void GetEnumerator_WhenTextHasEmptyLines_ShouldYieldThemAsEmptyStrings()
    {
        // Arrange
        using StringReader reader = new StringReader("a\n\n\nb");

        // Act
        List<string> lines = ReadWithForeach(reader);

        // Assert
        lines.ShouldBe(new[] { "a", string.Empty, string.Empty, "b" });
    }

    [Fact]
    public void GetEnumerator_WhenInputIsEmpty_ShouldYieldNothing()
    {
        // Arrange
        using StringReader reader = new StringReader(string.Empty);

        // Act
        List<string> lines = ReadWithForeach(reader);

        // Assert
        lines.ShouldBeEmpty();
    }

    [Fact]
    public void GetEnumerator_WhenOnlyTheFirstLineIsRead_ShouldLeaveTheRestUnread()
    {
        // Arrange
        using StringReader reader = new StringReader("a\nb\nc");
        using IEnumerator<string> enumerator = reader.GetEnumerator();

        // Act
        enumerator.MoveNext();
        string rest = reader.ReadToEnd();

        // Assert
        enumerator.Current.ShouldBe("a");
        rest.ShouldBe("b\nc");
    }

    [Fact]
    public void GetEnumerator_WhenReaderIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        TextReader reader = null!;

        // Act
        Action act = () => reader.GetEnumerator();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("reader");
    }

    [Fact]
    public void GetEnumerator_WhenEnumerationEnds_ShouldNotDisposeTheReader()
    {
        // Arrange
        using StringReader reader = new StringReader("a");
        ReadWithForeach(reader);

        // Act
        Func<int> act = () => reader.Peek();

        // Assert
        Should.NotThrow(act).ShouldBe(-1);
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenTextHasMixedLineEndings_ShouldYieldLinesWithoutTerminators()
    {
        // Arrange
        using StringReader reader = new StringReader("first\r\nsecond\nthird");

        // Act
        List<string> lines = await ReadWithAwaitForeachAsync(reader);

        // Assert
        lines.ShouldBe(new[] { "first", "second", "third" });
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenTextHasEmptyLines_ShouldYieldThemAsEmptyStrings()
    {
        // Arrange
        using StringReader reader = new StringReader("a\r\n\r\nb\n");

        // Act
        List<string> lines = await ReadWithAwaitForeachAsync(reader);

        // Assert
        lines.ShouldBe(new[] { "a", string.Empty, "b" });
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenInputIsEmpty_ShouldYieldNothing()
    {
        // Arrange
        using StringReader reader = new StringReader(string.Empty);

        // Act
        List<string> lines = await ReadWithAwaitForeachAsync(reader);

        // Assert
        lines.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenOnlyTheFirstLineIsRead_ShouldLeaveTheRestUnread()
    {
        // Arrange
        using StringReader reader = new StringReader("a\nb\nc");
        IAsyncEnumerator<string> enumerator = reader.GetAsyncEnumerator();

        // Act
        await enumerator.MoveNextAsync();
        string first = enumerator.Current;
        string rest = reader.ReadToEnd();
        await enumerator.DisposeAsync();

        // Assert
        first.ShouldBe("a");
        rest.ShouldBe("b\nc");
    }

    [Fact]
    public void GetAsyncEnumerator_WhenReaderIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        TextReader reader = null!;

        // Act
        Action act = () => reader.GetAsyncEnumerator();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("reader");
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenTokenIsAlreadyCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using StringReader reader = new StringReader("a\nb");
        CancellationToken cancelled = new CancellationToken(canceled: true);
        IAsyncEnumerator<string> enumerator = reader.GetAsyncEnumerator(cancelled);

        // Act
        Func<Task> act = async () => await enumerator.MoveNextAsync();

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenCancelledBetweenLines_ShouldStopBeforeTheNextLine()
    {
        // Arrange
        using StringReader reader = new StringReader("a\nb\nc");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        IAsyncEnumerator<string> enumerator = reader.GetAsyncEnumerator(cancellation.Token);
        bool firstMoved = await enumerator.MoveNextAsync();
        string first = enumerator.Current;

        // Act
        cancellation.Cancel();
        Func<Task> act = async () => await enumerator.MoveNextAsync();

        // Assert
        firstMoved.ShouldBeTrue();
        first.ShouldBe("a");
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    private static List<string> ReadWithForeach(TextReader reader)
    {
        List<string> lines = new List<string>();
        foreach (string line in reader)
        {
            lines.Add(line);
        }

        return lines;
    }

    private static async Task<List<string>> ReadWithAwaitForeachAsync(TextReader reader)
    {
        List<string> lines = new List<string>();
        await foreach (string line in reader)
        {
            lines.Add(line);
        }

        return lines;
    }
}
