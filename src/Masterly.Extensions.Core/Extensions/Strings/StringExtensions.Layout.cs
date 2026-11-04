using System.Text;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const char Space = ' ';
    private const char Tab = '\t';
    private static readonly char[] LineBreakChars = { '\r', '\n' };

    /// <summary>
    /// Puts <paramref name="count"/> spaces in front of every line, including the first.
    /// Blank lines stay empty, and the line-ending style of the text (<c>\r\n</c> or <c>\n</c>) is kept.
    /// </summary>
    /// <example><c>"a\nb".Indent(2)</c> returns <c>"  a\n  b"</c>.</example>
    /// <param name="text">The text.</param>
    /// <param name="count">The number of spaces.</param>
    /// <returns>The indented text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public static string Indent(this string text, int count)
    {
        Check.NotNull(text);
        Check.NotNegative(count);

        return text.Indent(new string(Space, count));
    }

    /// <summary>
    /// Puts <paramref name="prefix"/> in front of every line, including the first.
    /// Blank lines stay empty, and the line-ending style of the text (<c>\r\n</c> or <c>\n</c>) is kept.
    /// </summary>
    /// <example><c>"a\n\nb".Indent("> ")</c> returns <c>"> a\n\n> b"</c>.</example>
    /// <param name="text">The text.</param>
    /// <param name="prefix">The prefix for each line.</param>
    /// <returns>The indented text.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> or <paramref name="prefix"/> is <c>null</c>.
    /// </exception>
    public static string Indent(this string text, string prefix)
    {
        Check.NotNull(text);
        Check.NotNull(prefix);

        return TransformLines(text, line => string.IsNullOrWhiteSpace(line) ? line : prefix + line);
    }

    /// <summary>
    /// Removes the leading whitespace that every non-blank line has in common (like Python's
    /// <c>textwrap.dedent</c>). Whitespace-only lines become empty. Handy with raw string literals, whose
    /// indentation follows the code rather than the output.
    /// </summary>
    /// <example><c>"    a\n      b".Dedent()</c> returns <c>"a\n  b"</c>.</example>
    /// <param name="text">The text.</param>
    /// <returns>The text with the common margin removed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string Dedent(this string text)
    {
        Check.NotNull(text);

        int marginLength = FindCommonMargin(text)?.Length ?? 0;

        return TransformLines(
            text,
            line => string.IsNullOrWhiteSpace(line) ? string.Empty : line.Substring(marginLength));
    }

    /// <summary>
    /// Removes up to <paramref name="count"/> leading spaces or tabs from every line (a tab counts as one).
    /// </summary>
    /// <example><c>"    a\n  b".Dedent(2)</c> returns <c>"  a\nb"</c>.</example>
    /// <param name="text">The text.</param>
    /// <param name="count">The largest number of leading whitespace characters to remove per line.</param>
    /// <returns>The text with up to <paramref name="count"/> characters removed from each line.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public static string Dedent(this string text, int count)
    {
        Check.NotNull(text);
        Check.NotNegative(count);

        return TransformLines(text, line => line.Substring(Math.Min(count, LeadingWhitespaceLength(line))));
    }

    /// <summary>
    /// Centers the text in a field of <paramref name="width"/> spaces. When the padding is odd, the extra
    /// space goes on the right. Text that is already as wide as the field is returned unchanged.
    /// </summary>
    /// <example><c>"hi".Center(7)</c> returns <c>"  hi   "</c>.</example>
    /// <param name="text">The text.</param>
    /// <param name="width">The field width.</param>
    /// <returns>The centered text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is negative.</exception>
    public static string Center(this string text, int width)
    {
        return text.Center(width, Space);
    }

    /// <summary>
    /// Centers the text in a field of <paramref name="width"/> characters. When the padding is odd, the extra
    /// character goes on the right. Text that is already as wide as the field is returned unchanged.
    /// </summary>
    /// <example><c>"Title".Center(11, '=')</c> returns <c>"===Title==="</c>.</example>
    /// <param name="text">The text.</param>
    /// <param name="width">The field width.</param>
    /// <param name="padding">The character used on both sides.</param>
    /// <returns>The centered text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is negative.</exception>
    public static string Center(this string text, int width, char padding)
    {
        Check.NotNull(text);
        Check.NotNegative(width);

        if (text.Length >= width)
        {
            return text;
        }

        int total = width - text.Length;
        int left = total / 2;

        return new StringBuilder(width)
            .Append(padding, left)
            .Append(text)
            .Append(padding, total - left)
            .ToString();
    }

    /// <summary>
    /// Collapses every run of whitespace (spaces, tabs, line breaks) into a single space and trims the ends.
    /// </summary>
    /// <example><c>"  a \t b\r\n c ".NormalizeWhitespace()</c> returns <c>"a b c"</c>.</example>
    /// <param name="text">The text.</param>
    /// <returns>The text with normalized whitespace.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string NormalizeWhitespace(this string text)
    {
        Check.NotNull(text);

        StringBuilder builder = new StringBuilder(text.Length);
        bool pendingSpace = false;

        foreach (char character in text)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(Space);
                pendingSpace = false;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Repeats the text <paramref name="count"/> times.
    /// </summary>
    /// <example><c>"ab".Repeat(3)</c> returns <c>"ababab"</c>.</example>
    /// <param name="text">The text.</param>
    /// <param name="count">How many times to repeat it. Zero returns an empty string.</param>
    /// <returns>The repeated text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public static string Repeat(this string text, int count)
    {
        Check.NotNull(text);
        Check.NotNegative(count);

        if (count == 0 || text.Length == 0)
        {
            return string.Empty;
        }

        if (count == 1)
        {
            return text;
        }

        StringBuilder builder = new StringBuilder(checked(text.Length * count));
        for (int i = 0; i < count; i++)
        {
            builder.Append(text);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Repeats the character <paramref name="count"/> times.
    /// </summary>
    /// <example><c>'-'.Repeat(10)</c> returns <c>"----------"</c>.</example>
    /// <param name="character">The character.</param>
    /// <param name="count">How many times to repeat it. Zero returns an empty string.</param>
    /// <returns>A string of <paramref name="count"/> copies of the character.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public static string Repeat(this char character, int count)
    {
        Check.NotNegative(count);

        return new string(character, count);
    }

    /// <summary>
    /// Removes the trailing whitespace from every line, keeping the line endings.
    /// </summary>
    /// <example><c>"a  \nb \t\n".TrimLines()</c> returns <c>"a\nb\n"</c>.</example>
    /// <param name="text">The text.</param>
    /// <returns>The text without trailing whitespace on any line.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string TrimLines(this string text)
    {
        Check.NotNull(text);

        return TransformLines(text, line => line.TrimEnd());
    }

    /// <summary>
    /// Applies <paramref name="transform"/> to every line and keeps each line break exactly as it was.
    /// </summary>
    private static string TransformLines(string text, Func<string, string> transform)
    {
        StringBuilder builder = new StringBuilder(text.Length);
        int start = 0;

        while (true)
        {
            int end = text.IndexOfAny(LineBreakChars, start);
            if (end < 0)
            {
                builder.Append(transform(text.Substring(start)));
                return builder.ToString();
            }

            int breakLength = text[end] == '\r' && end + 1 < text.Length && text[end + 1] == '\n' ? 2 : 1;
            builder.Append(transform(text.Substring(start, end - start)));
            builder.Append(text, end, breakLength);
            start = end + breakLength;
        }
    }

    /// <summary>
    /// Finds the longest leading-whitespace prefix shared by every non-blank line, or <c>null</c> if the text
    /// has no non-blank line.
    /// </summary>
    private static string? FindCommonMargin(string text)
    {
        string? margin = null;

        foreach (string line in text.SplitToLines())
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string leading = line.Substring(0, LeadingWhitespaceLength(line));
            margin = margin is null ? leading : margin.CommonPrefix(leading);

            if (margin.Length == 0)
            {
                return margin;
            }
        }

        return margin;
    }

    private static int LeadingWhitespaceLength(string line)
    {
        int length = 0;
        while (length < line.Length && (line[length] == Space || line[length] == Tab))
        {
            length++;
        }

        return length;
    }
}
