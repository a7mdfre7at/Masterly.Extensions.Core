using System.Diagnostics.CodeAnalysis;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for <see cref="string"/>.
/// </summary>
/// <remarks>
/// Null handling: predicates (Contains*, StartsWith*, EndsWith*, ...) return <c>false</c> when the
/// string itself is <c>null</c>, and throw <see cref="ArgumentNullException"/> when a value to look
/// for is <c>null</c>. Comparisons are ordinal unless a <see cref="StringComparison"/> is passed.
/// The class name keeps its original spelling so existing static calls keep compiling.
/// </remarks>
public static partial class StringExtentions
{
    /// <summary>
    /// Checks whether the string contains <paramref name="toCheck"/>, ignoring case (ordinal).
    /// </summary>
    /// <param name="str">The string to search in. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The value to look for.</param>
    /// <returns><c>true</c> if the value occurs in the string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> is <c>null</c>.</exception>
    public static bool ContainsIgnoreCase(this string? str, string toCheck)
    {
        return str.ContainsAny(StringComparison.OrdinalIgnoreCase, toCheck);
    }

    /// <summary>
    /// Checks whether the string contains any of the given values, ignoring case (ordinal).
    /// </summary>
    /// <param name="str">The string to search in. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The values to look for.</param>
    /// <returns><c>true</c> if at least one value occurs in the string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> or one of its items is <c>null</c>.</exception>
    public static bool ContainsIgnoreCase(this string? str, params string[] toCheck)
    {
        return str.ContainsAny(StringComparison.OrdinalIgnoreCase, toCheck);
    }

    /// <summary>
    /// Checks whether the string contains <paramref name="toCheck"/> using the given comparison.
    /// </summary>
    /// <param name="str">The string to search in.</param>
    /// <param name="comp">The comparison to use.</param>
    /// <param name="toCheck">The value to look for.</param>
    /// <returns><c>true</c> if the value occurs in the string.</returns>
    [Obsolete("The comparison argument makes 'IgnoreCase' misleading. Use ContainsAny(comparison, values) instead.")]
    public static bool ContainsIgnoreCase(this string? str, StringComparison comp, string toCheck)
    {
        return str.ContainsAny(comp, toCheck);
    }

    /// <summary>
    /// Checks whether the string contains any of the given values using the given comparison.
    /// </summary>
    /// <param name="str">The string to search in.</param>
    /// <param name="comp">The comparison to use.</param>
    /// <param name="toCheck">The values to look for.</param>
    /// <returns><c>true</c> if at least one value occurs in the string.</returns>
    [Obsolete("The comparison argument makes 'IgnoreCase' misleading. Use ContainsAny(comparison, values) instead.")]
    public static bool ContainsIgnoreCase(this string? str, StringComparison comp, params string[] toCheck)
    {
        return str.ContainsAny(comp, toCheck);
    }

    /// <summary>
    /// Checks whether the string contains any of the given values (ordinal, case-sensitive).
    /// </summary>
    /// <param name="str">The string to search in. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The values to look for.</param>
    /// <returns><c>true</c> if at least one value occurs in the string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> or one of its items is <c>null</c>.</exception>
    public static bool Contains(this string? str, params string[] toCheck)
    {
        return str.ContainsAny(StringComparison.Ordinal, toCheck);
    }

    /// <summary>
    /// Checks whether the string contains any of the given values using the given comparison.
    /// </summary>
    /// <param name="str">The string to search in. <c>null</c> returns <c>false</c>.</param>
    /// <param name="comparison">The comparison to use.</param>
    /// <param name="toCheck">The values to look for.</param>
    /// <returns><c>true</c> if at least one value occurs in the string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> or one of its items is <c>null</c>.</exception>
    public static bool ContainsAny(this string? str, StringComparison comparison, params string[] toCheck)
    {
        return MatchesAny(str, toCheck, comparison, static (s, value, c) => s.IndexOf(value, c) >= 0);
    }

    /// <summary>
    /// Compares two strings ignoring case (ordinal). Two <c>null</c> strings are equal.
    /// </summary>
    /// <param name="str">The first string.</param>
    /// <param name="toCheck">The second string.</param>
    /// <returns><c>true</c> if both strings are equal ignoring case, or both are <c>null</c>.</returns>
    public static bool EqualsIgnoreCase(this string? str, string? toCheck)
    {
        return string.Equals(str, toCheck, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks whether the string is valid, unpadded-by-whitespace Base64.
    /// </summary>
    /// <param name="base64String">The string to check. <c>null</c> or empty returns <c>false</c>.</param>
    /// <returns><c>true</c> if the string decodes as Base64.</returns>
    public static bool IsBase64(this string? base64String)
    {
        if (string.IsNullOrEmpty(base64String) || base64String.Length % 4 != 0)
        {
            return false;
        }

        foreach (char character in base64String)
        {
            if (char.IsWhiteSpace(character))
            {
                return false;
            }
        }

        byte[] buffer = new byte[base64String.Length / 4 * 3];
        return Convert.TryFromBase64String(base64String, buffer, out int _);
    }

    /// <summary>
    /// Checks whether the string starts with any of the given values (ordinal, case-sensitive).
    /// </summary>
    /// <param name="str">The string to check. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The prefixes to look for.</param>
    /// <returns><c>true</c> if the string starts with at least one prefix.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> or one of its items is <c>null</c>.</exception>
    public static bool StartsWith(this string? str, params string[] toCheck)
    {
        return MatchesAny(str, toCheck, StringComparison.Ordinal, static (s, value, c) => s.StartsWith(value, c));
    }

    /// <summary>
    /// Checks whether the string starts with <paramref name="toCheck"/>, ignoring case (ordinal).
    /// </summary>
    /// <param name="str">The string to check. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The prefix to look for.</param>
    /// <returns><c>true</c> if the string starts with the prefix.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> is <c>null</c>.</exception>
    public static bool StartsWithIgnoreCase(this string? str, string toCheck)
    {
        return str.StartsWithIgnoreCase(new[] { toCheck });
    }

    /// <summary>
    /// Checks whether the string starts with any of the given values, ignoring case (ordinal).
    /// </summary>
    /// <param name="str">The string to check. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The prefixes to look for.</param>
    /// <returns><c>true</c> if the string starts with at least one prefix.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> or one of its items is <c>null</c>.</exception>
    public static bool StartsWithIgnoreCase(this string? str, params string[] toCheck)
    {
        return MatchesAny(
            str,
            toCheck,
            StringComparison.OrdinalIgnoreCase,
            static (s, value, c) => s.StartsWith(value, c));
    }

    /// <summary>
    /// Checks whether the string ends with any of the given values (ordinal, case-sensitive).
    /// </summary>
    /// <param name="str">The string to check. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The suffixes to look for.</param>
    /// <returns><c>true</c> if the string ends with at least one suffix.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> or one of its items is <c>null</c>.</exception>
    public static bool EndsWith(this string? str, params string[] toCheck)
    {
        return MatchesAny(str, toCheck, StringComparison.Ordinal, static (s, value, c) => s.EndsWith(value, c));
    }

    /// <summary>
    /// Checks whether the string ends with <paramref name="toCheck"/>, ignoring case (ordinal).
    /// </summary>
    /// <param name="str">The string to check. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The suffix to look for.</param>
    /// <returns><c>true</c> if the string ends with the suffix.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> is <c>null</c>.</exception>
    public static bool EndsWithIgnoreCase(this string? str, string toCheck)
    {
        return str.EndsWithIgnoreCase(new[] { toCheck });
    }

    /// <summary>
    /// Checks whether the string ends with any of the given values, ignoring case (ordinal).
    /// </summary>
    /// <param name="str">The string to check. <c>null</c> returns <c>false</c>.</param>
    /// <param name="toCheck">The suffixes to look for.</param>
    /// <returns><c>true</c> if the string ends with at least one suffix.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toCheck"/> or one of its items is <c>null</c>.</exception>
    public static bool EndsWithIgnoreCase(this string? str, params string[] toCheck)
    {
        return MatchesAny(
            str,
            toCheck,
            StringComparison.OrdinalIgnoreCase,
            static (s, value, c) => s.EndsWith(value, c));
    }

    /// <summary>
    /// Indicates whether this string is <c>null</c> or <see cref="string.Empty"/>.
    /// </summary>
    /// <param name="str">The string to check.</param>
    /// <returns><c>true</c> if the string is <c>null</c> or empty.</returns>
    public static bool IsNullOrEmpty([NotNullWhen(false)] this string? str)
    {
        return string.IsNullOrEmpty(str);
    }

    /// <summary>
    /// Indicates whether this string is <c>null</c>, empty, or only white-space characters.
    /// </summary>
    /// <param name="str">The string to check.</param>
    /// <returns><c>true</c> if the string is <c>null</c>, empty or white space.</returns>
    public static bool IsNullOrWhiteSpace([NotNullWhen(false)] this string? str)
    {
        return string.IsNullOrWhiteSpace(str);
    }

    private static bool MatchesAny(
        string? str,
        string[] toCheck,
        StringComparison comparison,
        Func<string, string, StringComparison, bool> isMatch)
    {
        // Named 'toCheck' so errors report the public methods' parameter name.
        Check.NotNull(toCheck);

        foreach (string candidate in toCheck)
        {
            Check.NotNull(candidate, nameof(toCheck));
        }

        if (str is null)
        {
            return false;
        }

        foreach (string candidate in toCheck)
        {
            if (isMatch(str, candidate, comparison))
            {
                return true;
            }
        }

        return false;
    }
}
