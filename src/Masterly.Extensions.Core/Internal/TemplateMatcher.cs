using System;
using System.Collections.Generic;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Reads values out of text with a "/users/{id}/orders/{orderId}" template (the reverse of
/// <see cref="TemplateFormatter"/>). Matching is a single forward scan with no regex and no backtracking, so hostile
/// text cannot make it slow: each placeholder captures at least one character and ends at the first occurrence of
/// the literal that follows it; a placeholder at the end takes the rest; a literal at the end must end the text.
/// </summary>
internal static class TemplateMatcher
{
    private const char Open = '{';
    private const char Close = '}';

    public static Dictionary<string, string>? Match(string text, string template)
    {
        List<Segment> segments = Parse(template);
        Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
        if (segments.Count == 0)
        {
            return text.Length == 0 ? values : null;
        }

        int first = 0;
        int last = segments.Count - 1;
        int start = 0;
        int end = text.Length;

        if (!segments[first].IsPlaceholder)
        {
            if (!text.StartsWith(segments[first].Text, StringComparison.Ordinal))
            {
                return null;
            }

            start = segments[first].Text.Length;
            first++;
        }

        if (first > last)
        {
            return start == end ? values : null;
        }

        if (!segments[last].IsPlaceholder)
        {
            if (!text.EndsWith(segments[last].Text, StringComparison.Ordinal))
            {
                return null;
            }

            end -= segments[last].Text.Length;
            last--;
        }

        return MatchMiddle(text, segments, first, last, start, end, values) ? values : null;
    }

    // Between the outer literals the segments alternate placeholder, literal, placeholder, ..., placeholder.
    private static bool MatchMiddle(
        string text,
        List<Segment> segments,
        int first,
        int last,
        int start,
        int end,
        Dictionary<string, string> values)
    {
        int position = start;
        for (int i = first; i < last; i += 2)
        {
            string literal = segments[i + 1].Text;
            int searchFrom = position + 1;
            int found = searchFrom > end
                ? -1
                : text.IndexOf(literal, searchFrom, end - searchFrom, StringComparison.Ordinal);
            if (found < 0)
            {
                return false;
            }

            values[segments[i].Text] = text.Substring(position, found - position);
            position = found + literal.Length;
        }

        if (end - position < 1)
        {
            return false;
        }

        values[segments[last].Text] = text.Substring(position, end - position);
        return true;
    }

    private static List<Segment> Parse(string template)
    {
        List<Segment> segments = new List<Segment>();
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        int index = 0;

        while (index < template.Length)
        {
            int open = template.IndexOf(Open, index);
            if (open < 0)
            {
                segments.Add(new Segment(template.Substring(index), isPlaceholder: false));
                break;
            }

            int close = template.IndexOf(Close, open + 1);
            if (close < 0)
            {
                throw new FormatException($"The placeholder at position {open} is not closed.");
            }

            string name = template.Substring(open + 1, close - open - 1);
            ValidatePlaceholderName(name, names);
            if (open > index)
            {
                segments.Add(new Segment(template.Substring(index, open - index), isPlaceholder: false));
            }
            else if (segments.Count > 0)
            {
                throw new FormatException(
                    $"The placeholders '{{{segments[segments.Count - 1].Text}}}' and '{{{name}}}' must be separated "
                    + "by literal text.");
            }

            segments.Add(new Segment(name, isPlaceholder: true));
            index = close + 1;
        }

        return segments;
    }

    private static void ValidatePlaceholderName(string name, HashSet<string> names)
    {
        if (!IsPlaceholderName(name))
        {
            throw new FormatException($"'{{{name}}}' is not a valid placeholder; use letters, digits and '_'.");
        }

        if (!names.Add(name))
        {
            throw new FormatException($"The placeholder '{{{name}}}' appears more than once.");
        }
    }

    // [A-Za-z_][A-Za-z0-9_]*, ASCII only.
    private static bool IsPlaceholderName(string name)
    {
        if (name.Length == 0 || IsAsciiDigit(name[0]))
        {
            return false;
        }

        foreach (char character in name)
        {
            if (!IsAsciiLetter(character) && !IsAsciiDigit(character) && character != '_')
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAsciiLetter(char character)
    {
        return (character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z');
    }

    private static bool IsAsciiDigit(char character)
    {
        return character >= '0' && character <= '9';
    }

    private readonly struct Segment
    {
        public Segment(string text, bool isPlaceholder)
        {
            Text = text;
            IsPlaceholder = isPlaceholder;
        }

        /// <summary>Gets the literal text, or the placeholder name.</summary>
        public string Text { get; }

        public bool IsPlaceholder { get; }
    }
}
