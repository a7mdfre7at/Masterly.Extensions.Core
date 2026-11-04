using System.Collections.Generic;
using System.Linq;
using System.Text;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const char BoxHorizontal = '─';
    private const char BoxVertical = '│';
    private const char BoxTopLeft = '┌';
    private const char BoxTopRight = '┐';
    private const char BoxBottomLeft = '└';
    private const char BoxBottomRight = '┘';
    private const int BoxPadding = 1;

    /// <summary>
    /// Draws a box-drawing frame around the text (which may span several lines), with one space of padding on each
    /// side. Width is measured in UTF-16 characters, so East Asian wide characters and emoji can misalign the frame.
    /// </summary>
    /// <example>
    /// <code>
    /// "Hello\nWorld".ToBox()
    /// // ┌───────┐
    /// // │ Hello │
    /// // │ World │
    /// // └───────┘
    /// </code>
    /// </example>
    /// <param name="text">The text.</param>
    /// <returns>The framed text, using <see cref="Environment.NewLine"/> between lines.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string ToBox(this string text)
    {
        Check.NotNull(text);

        return text.ToBox(string.Empty);
    }

    /// <summary>
    /// Draws a box-drawing frame around the text (which may span several lines), with one space of padding on each
    /// side and <paramref name="title"/> embedded in the top border. A title wider than the text widens the box.
    /// Width is measured in UTF-16 characters, so East Asian wide characters and emoji can misalign the frame.
    /// </summary>
    /// <example>
    /// <code>
    /// "Hello\nWorld".ToBox("Greeting")
    /// // ┌─ Greeting ─┐
    /// // │ Hello      │
    /// // │ World      │
    /// // └────────────┘
    /// </code>
    /// </example>
    /// <param name="text">The text.</param>
    /// <param name="title">The title; empty draws a plain top border.</param>
    /// <returns>The framed text, using <see cref="Environment.NewLine"/> between lines.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> or <paramref name="title"/> is <c>null</c>.
    /// </exception>
    public static string ToBox(this string text, string title)
    {
        Check.NotNull(text);
        Check.NotNull(title);

        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        int innerWidth = Math.Max(
            lines.Max(line => line.Length) + (2 * BoxPadding),
            title.Length == 0 ? 0 : title.Length + (4 * BoxPadding));

        IEnumerable<string> rows = new[] { BoxTop(title, innerWidth) }
            .Concat(lines.Select(line => BoxRow(line, innerWidth)))
            .Append($"{BoxBottomLeft}{new string(BoxHorizontal, innerWidth)}{BoxBottomRight}");

        return string.Join(Environment.NewLine, rows);
    }

    private static string BoxTop(string title, int innerWidth)
    {
        if (title.Length == 0)
        {
            return $"{BoxTopLeft}{new string(BoxHorizontal, innerWidth)}{BoxTopRight}";
        }

        StringBuilder top = new StringBuilder()
            .Append(BoxTopLeft)
            .Append(BoxHorizontal)
            .Append(' ')
            .Append(title)
            .Append(' ')
            .Append(BoxHorizontal, innerWidth - title.Length - (3 * BoxPadding))
            .Append(BoxTopRight);

        return top.ToString();
    }

    private static string BoxRow(string line, int innerWidth)
    {
        return $"{BoxVertical} {line.PadRight(innerWidth - (2 * BoxPadding))} {BoxVertical}";
    }
}
