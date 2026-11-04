using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const int DefaultWordsPerMinute = 200;
    private const long DefaultMaxDecompressedBytes = 64L * 1024 * 1024;
    private const int CopyBufferSize = 81920;

    /// <summary>
    /// Word-wraps the text so no line is longer than <paramref name="width"/> characters.
    /// Existing line breaks are kept; a word longer than the width is split.
    /// </summary>
    /// <example><c>Console.WriteLine(description.Wrap(60));</c></example>
    /// <param name="text">The text.</param>
    /// <param name="width">The maximum line length. Must be at least 1.</param>
    /// <returns>The wrapped text, with <see cref="Environment.NewLine"/> between lines.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is below 1.</exception>
    public static string Wrap(this string text, int width)
    {
        Check.NotNull(text);
        Check.Positive(width);

        IEnumerable<string> lines = text.SplitToLines().SelectMany(paragraph => WrapParagraph(paragraph, width));
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// Reverses the text by user-visible characters, so emoji, flags and accented letters stay intact:
    /// <c>"👍🏽 héllo"</c> becomes <c>"olléh 👍🏽"</c> (a plain char reverse would break them).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The reversed text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string ReverseText(this string text)
    {
        Check.NotNull(text);

        List<string> elements = new List<string>();
        TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            elements.Add(enumerator.GetTextElement());
        }

        elements.Reverse();
        return string.Concat(elements);
    }

    /// <summary>
    /// Counts the words: runs of non-space characters that contain at least one letter or digit.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of words.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static int WordCount(this string text)
    {
        Check.NotNull(text);

        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Count(token => token.Any(char.IsLetterOrDigit));
    }

    /// <summary>
    /// Estimates how long the text takes to read at 200 words per minute.
    /// </summary>
    /// <example><c>$"{Math.Ceiling(article.ReadingTime().TotalMinutes)} min read"</c> → "4 min read"</example>
    /// <param name="text">The text.</param>
    /// <returns>The estimated reading time.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static TimeSpan ReadingTime(this string text)
    {
        return text.ReadingTime(DefaultWordsPerMinute);
    }

    /// <summary>
    /// Estimates how long the text takes to read.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="wordsPerMinute">The reading speed. Must be at least 1.</param>
    /// <returns>The estimated reading time.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="wordsPerMinute"/> is below 1.</exception>
    public static TimeSpan ReadingTime(this string text, int wordsPerMinute)
    {
        Check.Positive(wordsPerMinute);

        return TimeSpan.FromMinutes((double)text.WordCount() / wordsPerMinute);
    }

    /// <summary>
    /// Compresses the text (UTF-8, GZip) and returns it as Base64 — a compact form for storing or sending large
    /// text such as JSON. Reverse it with <see cref="Decompress"/>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The compressed text as Base64.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string Compress(this string text)
    {
        Check.NotNull(text);

        using MemoryStream output = new MemoryStream();
        using (GZipStream gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            gzip.Write(bytes, 0, bytes.Length);
        }

        return Convert.ToBase64String(output.ToArray());
    }

    /// <summary>
    /// Restores text produced by <see cref="Compress"/>. Stops at <paramref name="maxDecompressedBytes"/>
    /// (64 MB by default) so a small hostile input cannot expand into gigabytes (a "zip bomb").
    /// </summary>
    /// <param name="compressed">The Base64 text from <see cref="Compress"/>.</param>
    /// <param name="maxDecompressedBytes">The largest allowed decompressed size, in bytes.</param>
    /// <returns>The original text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="compressed"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not Base64.</exception>
    /// <exception cref="InvalidDataException">The data is not GZip, or it decompresses beyond the limit.</exception>
    public static string Decompress(this string compressed, long maxDecompressedBytes = DefaultMaxDecompressedBytes)
    {
        Check.NotNull(compressed);

        using MemoryStream input = new MemoryStream(Convert.FromBase64String(compressed));
        using GZipStream gzip = new GZipStream(input, CompressionMode.Decompress);
        using MemoryStream output = new MemoryStream();

        byte[] buffer = new byte[CopyBufferSize];
        int read;
        while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + read > maxDecompressedBytes)
            {
                throw new InvalidDataException($"The decompressed text is larger than {maxDecompressedBytes} bytes.");
            }

            output.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(output.ToArray());
    }

    private static IEnumerable<string> WrapParagraph(string paragraph, int width)
    {
        StringBuilder line = new StringBuilder();
        foreach (string word in paragraph.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (string piece in SplitLongWord(word, width))
            {
                if (line.Length > 0 && line.Length + 1 + piece.Length > width)
                {
                    yield return line.ToString();
                    line.Clear();
                }

                line.Append(line.Length > 0 ? " " : string.Empty).Append(piece);
            }
        }

        yield return line.ToString();
    }

    private static IEnumerable<string> SplitLongWord(string word, int width)
    {
        for (int start = 0; start < word.Length; start += width)
        {
            yield return word.Substring(start, Math.Min(width, word.Length - start));
        }
    }
}
