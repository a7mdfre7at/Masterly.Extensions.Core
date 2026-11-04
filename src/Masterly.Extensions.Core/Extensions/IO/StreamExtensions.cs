using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Masterly.Extensions.Core.Internal;

namespace System.IO;

/// <summary>
/// Extension methods for <see cref="Stream"/>. The stream is read from its current position and is not disposed.
/// </summary>
public static class StreamExtensions
{
    private const int ReadBufferSize = 4096;

    /// <summary>
    /// Reads the rest of the stream as text — a request body, a downloaded file, an embedded resource.
    /// A byte-order mark, if present, picks the encoding; otherwise <paramref name="encoding"/> (UTF-8 by default).
    /// </summary>
    /// <example><c>string body = await Request.Body.ReadAllTextAsync();</c></example>
    /// <param name="stream">The stream.</param>
    /// <param name="encoding">The encoding when there is no byte-order mark; UTF-8 if <c>null</c>.</param>
    /// <param name="cancellationToken">
    /// Cancels the read on every target framework: the token is passed to the stream's reads and checked between
    /// chunks, so a slow or stalled stream stops with an <see cref="OperationCanceledException"/>.
    /// </param>
    /// <returns>The text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <c>null</c>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Task<string> ReadAllTextAsync(
        this Stream stream,
        Encoding? encoding = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(stream);

        return ReadAllTextCoreAsync(stream, encoding ?? Encoding.UTF8, cancellationToken);
    }

    /// <summary>
    /// Reads the rest of the stream into a byte array.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <c>null</c>.</exception>
    public static Task<byte[]> ToByteArrayAsync(this Stream stream, CancellationToken cancellationToken = default)
    {
        Check.NotNull(stream);

        return ToByteArrayCoreAsync(stream, cancellationToken);
    }

    private static async Task<string> ReadAllTextCoreAsync(
        Stream stream,
        Encoding encoding,
        CancellationToken cancellationToken)
    {
        using StreamReader reader = new StreamReader(
            stream,
            encoding,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: ReadBufferSize,
            leaveOpen: true);

#if NET7_0_OR_GREATER
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
#else
        // ReadToEndAsync has no token overload before .NET 7, so read in chunks and pass the token to each read.
        StringBuilder text = new StringBuilder();
        char[] buffer = new char[ReadBufferSize];
        int read;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
            text.Append(buffer, 0, read);
        }
        while (read > 0);

        return text.ToString();
#endif
    }

    private static async Task<byte[]> ToByteArrayCoreAsync(Stream stream, CancellationToken cancellationToken)
    {
        using MemoryStream buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return buffer.ToArray();
    }
}
