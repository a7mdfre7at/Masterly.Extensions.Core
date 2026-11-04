using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Regular-expression helpers. Every regex has a timeout, so hostile input cannot hang the caller (ReDoS).
/// </summary>
internal static class TextPatterns
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
    private static readonly char[] UrlTrailingPunctuation = { '.', ',', ';', ':', '!', '?' };

    private static readonly Regex EmailPattern = new Regex(
        @"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}",
        RegexOptions.CultureInvariant,
        MatchTimeout);

    private static readonly Regex UrlPattern = new Regex(
        @"https?://[^\s<>""'()\[\]{}]+",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        MatchTimeout);

    private static readonly Regex PlaceholderName = new Regex(
        "^[A-Za-z_][A-Za-z0-9_]*$",
        RegexOptions.CultureInvariant,
        MatchTimeout);

    private static readonly Regex ByteSizePattern = new Regex(
        @"^\s*(?<value>\d+(\.\d+)?)\s*(?<unit>[a-z]*)\s*$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        MatchTimeout);

    private static readonly Regex CompactNumberPattern = new Regex(
        @"^\s*(?<value>[-+]?(\d{1,3}(,\d{3})+|\d+)(\.\d+)?)\s*(?<suffix>[a-z]*)\s*$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        MatchTimeout);

    public static IReadOnlyList<string> ExtractEmails(string text)
    {
        return EmailPattern.Matches(text).Cast<Match>().Select(match => match.Value).ToList();
    }

    public static IReadOnlyList<string> ExtractUrls(string text)
    {
        return UrlPattern.Matches(text).Cast<Match>()
            .Select(match => match.Value.TrimEnd(UrlTrailingPunctuation))
            .ToList();
    }

    public static Match MatchByteSize(string text)
    {
        return ByteSizePattern.Match(text);
    }

    public static Match MatchCompactNumber(string text)
    {
        return CompactNumberPattern.Match(text);
    }

    /// <summary>
    /// Turns "/users/{id}/orders/{orderId}" into an anchored regex with one named group per placeholder.
    /// </summary>
    public static Regex BuildTemplateRegex(string template)
    {
        StringBuilder pattern = new StringBuilder("^");
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        int index = 0;

        while (index < template.Length)
        {
            int open = template.IndexOf('{', index);
            if (open < 0)
            {
                pattern.Append(Regex.Escape(template.Substring(index)));
                break;
            }

            int close = template.IndexOf('}', open + 1);
            if (close < 0)
            {
                throw new FormatException($"The placeholder at position {open} is not closed.");
            }

            string name = template.Substring(open + 1, close - open - 1);
            ValidatePlaceholderName(name, names);
            pattern.Append(Regex.Escape(template.Substring(index, open - index))).Append($"(?<{name}>.+?)");
            index = close + 1;
        }

        return new Regex(pattern.Append('$').ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline, MatchTimeout);
    }

    private static void ValidatePlaceholderName(string name, HashSet<string> names)
    {
        if (!PlaceholderName.IsMatch(name))
        {
            throw new FormatException($"'{{{name}}}' is not a valid placeholder; use letters, digits and '_'.");
        }

        if (!names.Add(name))
        {
            throw new FormatException($"The placeholder '{{{name}}}' appears more than once.");
        }
    }
}
