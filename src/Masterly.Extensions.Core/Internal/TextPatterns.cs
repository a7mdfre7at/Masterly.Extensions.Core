using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Regular-expression helpers. Every regex has a timeout, so hostile input cannot hang the caller (ReDoS), and
/// anchored patterns use \A and \z, never ^ and $ (which also match before a final line feed).
/// </summary>
internal static class TextPatterns
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
    private static readonly char[] UrlTrailingPunctuation = { '.', ',', ';', ':', '!', '?' };

    private static readonly Regex EmailPattern = new Regex(
        @"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}",
        RegexOptions.CultureInvariant,
        MatchTimeout);

    // \A and \z (not ^ and $) so a trailing line feed never matches. The lookahead limits the whole local part to 64
    // characters; the local part is dot-separated atoms; the domain is labels of letters, digits and inner hyphens,
    // ending in a 2+ letter TLD.
    private static readonly Regex StrictEmailPattern = new Regex(
        @"\A(?=[^@]{1,64}@)[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*"
            + @"@([A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,}\z",
        RegexOptions.CultureInvariant,
        MatchTimeout);

    private static readonly Regex UrlPattern = new Regex(
        @"https?://[^\s<>""'()\[\]{}]+",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        MatchTimeout);

    // \A and \z anchor the whole text; surrounding white space is allowed only through the explicit \s* parts.
    private static readonly Regex ByteSizePattern = new Regex(
        @"\A\s*(?<value>[0-9]+(\.[0-9]+)?)\s*(?<unit>[a-z]*)\s*\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        MatchTimeout);

    private static readonly Regex CompactNumberPattern = new Regex(
        @"^\s*(?<value>[-+]?(\d{1,3}(,\d{3})+|\d+)(\.\d+)?)\s*(?<suffix>[a-z]*)\s*$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        MatchTimeout);

    public static bool IsEmail(string text)
    {
        return StrictEmailPattern.IsMatch(text);
    }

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
}
