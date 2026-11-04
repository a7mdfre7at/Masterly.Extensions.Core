using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const char WildcardAny = '*';
    private const char WildcardOne = '?';

    /// <summary>
    /// Checks whether the text matches a glob pattern, where <c>*</c> stands for any run of characters (even
    /// none) and <c>?</c> for exactly one. Ordinal and case-sensitive. The match is iterative, so hostile
    /// patterns cannot cause deep recursion or catastrophic backtracking.
    /// </summary>
    /// <example><c>"report-2024.csv".MatchesWildcard("report-*.csv")</c> returns <c>true</c>.</example>
    /// <param name="text">The text to test. <c>null</c> returns <c>false</c>.</param>
    /// <param name="pattern">The glob pattern.</param>
    /// <returns><c>true</c> if the whole text matches the pattern.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pattern"/> is <c>null</c>.</exception>
    public static bool MatchesWildcard(this string? text, string pattern)
    {
        return text.MatchesWildcard(pattern, ignoreCase: false);
    }

    /// <summary>
    /// Checks whether the text matches a glob pattern, where <c>*</c> stands for any run of characters (even
    /// none) and <c>?</c> for exactly one. Ordinal. The match is iterative, so hostile patterns cannot cause
    /// deep recursion or catastrophic backtracking.
    /// </summary>
    /// <example><c>"Report.CSV".MatchesWildcard("*.csv", ignoreCase: true)</c> returns <c>true</c>.</example>
    /// <param name="text">The text to test. <c>null</c> returns <c>false</c>.</param>
    /// <param name="pattern">The glob pattern.</param>
    /// <param name="ignoreCase"><c>true</c> to ignore case.</param>
    /// <returns><c>true</c> if the whole text matches the pattern.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pattern"/> is <c>null</c>.</exception>
    public static bool MatchesWildcard(this string? text, string pattern, bool ignoreCase)
    {
        Check.NotNull(pattern);

        if (text is null)
        {
            return false;
        }

        int textIndex = 0;
        int patternIndex = 0;
        int lastStar = -1;
        int textAfterStar = 0;

        while (textIndex < text.Length)
        {
            if (patternIndex < pattern.Length && pattern[patternIndex] == WildcardAny)
            {
                lastStar = patternIndex;
                textAfterStar = textIndex;
                patternIndex++;
            }
            else if (patternIndex < pattern.Length
                && IsSingleCharMatch(pattern[patternIndex], text[textIndex], ignoreCase))
            {
                textIndex++;
                patternIndex++;
            }
            else if (lastStar >= 0)
            {
                patternIndex = lastStar + 1;
                textAfterStar++;
                textIndex = textAfterStar;
            }
            else
            {
                return false;
            }
        }

        while (patternIndex < pattern.Length && pattern[patternIndex] == WildcardAny)
        {
            patternIndex++;
        }

        return patternIndex == pattern.Length;
    }

    /// <summary>
    /// Counts the non-overlapping occurrences of <paramref name="value"/> (ordinal, case-sensitive).
    /// </summary>
    /// <example><c>"banana".CountOccurrences("ana")</c> returns <c>1</c>.</example>
    /// <param name="text">The text to search. <c>null</c> returns <c>0</c>.</param>
    /// <param name="value">The value to count.</param>
    /// <returns>The number of occurrences.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="value"/> is empty.</exception>
    public static int CountOccurrences(this string? text, string value)
    {
        return text.CountOccurrences(value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Counts the non-overlapping occurrences of <paramref name="value"/>.
    /// </summary>
    /// <example><c>"Aa aA".CountOccurrences("aa", StringComparison.OrdinalIgnoreCase)</c> returns <c>2</c>.</example>
    /// <param name="text">The text to search. <c>null</c> returns <c>0</c>.</param>
    /// <param name="value">The value to count.</param>
    /// <param name="comparison">How to compare.</param>
    /// <returns>The number of occurrences.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="value"/> is empty.</exception>
    public static int CountOccurrences(this string? text, string value, StringComparison comparison)
    {
        Check.NotNull(value);
        if (value.Length == 0)
        {
            throw new ArgumentException("The value to count cannot be empty.", nameof(value));
        }

        if (text is null)
        {
            return 0;
        }

        int count = 0;
        int index = text.IndexOf(value, comparison);
        while (index >= 0)
        {
            count++;
            index = text.IndexOf(value, index + value.Length, comparison);
        }

        return count;
    }

    /// <summary>
    /// Counts how many times the character occurs.
    /// </summary>
    /// <example><c>"a,b,c".CountOccurrences(',')</c> returns <c>2</c>.</example>
    /// <param name="text">The text to search. <c>null</c> returns <c>0</c>.</param>
    /// <param name="value">The character to count.</param>
    /// <returns>The number of occurrences.</returns>
    public static int CountOccurrences(this string? text, char value)
    {
        if (text is null)
        {
            return 0;
        }

        int count = 0;
        foreach (char character in text)
        {
            if (character == value)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Returns the longest prefix (ordinal) that both strings share.
    /// </summary>
    /// <example><c>"interstellar".CommonPrefix("internet")</c> returns <c>"inter"</c>.</example>
    /// <param name="text">The first string.</param>
    /// <param name="other">The second string.</param>
    /// <returns>The common prefix, possibly empty.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> or <paramref name="other"/> is <c>null</c>.
    /// </exception>
    public static string CommonPrefix(this string text, string other)
    {
        Check.NotNull(text);
        Check.NotNull(other);

        int length = 0;
        int limit = Math.Min(text.Length, other.Length);
        while (length < limit && text[length] == other[length])
        {
            length++;
        }

        return text.Substring(0, length);
    }

    /// <summary>
    /// Returns the longest suffix (ordinal) that both strings share.
    /// </summary>
    /// <example><c>"walking".CommonSuffix("talking")</c> returns <c>"alking"</c>.</example>
    /// <param name="text">The first string.</param>
    /// <param name="other">The second string.</param>
    /// <returns>The common suffix, possibly empty.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> or <paramref name="other"/> is <c>null</c>.
    /// </exception>
    public static string CommonSuffix(this string text, string other)
    {
        Check.NotNull(text);
        Check.NotNull(other);

        int length = 0;
        int limit = Math.Min(text.Length, other.Length);
        while (length < limit && text[text.Length - 1 - length] == other[other.Length - 1 - length])
        {
            length++;
        }

        return text.Substring(text.Length - length);
    }

    /// <summary>
    /// Checks whether the two strings are anagrams: the same letters and digits in any order, ignoring case,
    /// whitespace and punctuation. Two strings without any letter or digit count as anagrams.
    /// </summary>
    /// <example><c>"Dormitory".IsAnagramOf("dirty room")</c> returns <c>true</c>.</example>
    /// <param name="text">The first string. <c>null</c> returns <c>false</c>.</param>
    /// <param name="other">The second string.</param>
    /// <returns><c>true</c> if the strings are anagrams of each other.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <c>null</c>.</exception>
    public static bool IsAnagramOf(this string? text, string other)
    {
        Check.NotNull(other);

        if (text is null)
        {
            return false;
        }

        char[] left = CollectLettersAndDigits(text);
        char[] right = CollectLettersAndDigits(other);
        if (left.Length != right.Length)
        {
            return false;
        }

        Array.Sort(left);
        Array.Sort(right);

        return left.AsSpan().SequenceEqual(right);
    }

    private static bool IsSingleCharMatch(char patternChar, char textChar, bool ignoreCase)
    {
        if (patternChar == WildcardOne || patternChar == textChar)
        {
            return true;
        }

        return ignoreCase && char.ToUpperInvariant(patternChar) == char.ToUpperInvariant(textChar);
    }

    private static char[] CollectLettersAndDigits(string text)
    {
        char[] buffer = new char[text.Length];
        int length = 0;

        foreach (char character in text)
        {
            if (char.IsLetterOrDigit(character))
            {
                buffer[length++] = char.ToLowerInvariant(character);
            }
        }

        Array.Resize(ref buffer, length);
        return buffer;
    }
}
