using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Masterly.Extensions.Core.Internal;

namespace System.IO;

/// <summary>
/// Lets <c>foreach</c> and <c>await foreach</c> read a <see cref="TextReader"/> line by line:
/// <code>
/// await foreach (string line in streamReader) { ... }
/// foreach (string line in new StringReader(text)) { ... }
/// </code>
/// Lines are read lazily, so large files are never loaded at once. The reader is not disposed.
/// </summary>
public static class TextReaderExtensions
{
    /// <summary>
    /// Enumerates the remaining lines of the reader.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <returns>An enumerator over the lines, without line terminators.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <c>null</c>.</exception>
    public static IEnumerator<string> GetEnumerator(this TextReader reader)
    {
        Check.NotNull(reader);

        return ReadLines(reader).GetEnumerator();
    }

    /// <summary>
    /// Asynchronously enumerates the remaining lines of the reader.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="cancellationToken">Stops the enumeration between lines.</param>
    /// <returns>An async enumerator over the lines, without line terminators.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <c>null</c>.</exception>
    public static IAsyncEnumerator<string> GetAsyncEnumerator(
        this TextReader reader,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(reader);

        return ReadLinesAsync(reader, cancellationToken).GetAsyncEnumerator(cancellationToken);
    }

    private static IEnumerable<string> ReadLines(TextReader reader)
    {
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            yield return line;
        }
    }

    private static async IAsyncEnumerable<string> ReadLinesAsync(
        TextReader reader,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return line;
        }
    }
}
