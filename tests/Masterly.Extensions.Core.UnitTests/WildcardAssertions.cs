using System;
using System.Text.RegularExpressions;
using Shouldly;

namespace Masterly.Extensions.Core.UnitTests;

/// <summary>
/// Shouldly has no wildcard match, which exception-message checks rely on: <c>*</c> matches any text
/// (including line breaks) and <c>?</c> one character. The match is case-sensitive.
/// </summary>
internal static class WildcardAssertions
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(5);

    public static void ShouldMatchWildcard(this string? actual, string pattern)
    {
        actual.ShouldNotBeNull();
        string regex = "^" + Regex.Escape(pattern).Replace(@"\*", ".*").Replace(@"\?", ".") + "$";
        bool matches = Regex.IsMatch(actual, regex, RegexOptions.Singleline, MatchTimeout);
        matches.ShouldBeTrue($"Expected the text to match the wildcard pattern \"{pattern}\", but it was \"{actual}\".");
    }
}
