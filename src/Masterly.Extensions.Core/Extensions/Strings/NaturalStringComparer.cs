using System.Collections.Generic;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Compares strings the way people read them: runs of digits compare by numeric value, everything else ordinally,
/// so <c>"file2"</c> sorts before <c>"file10"</c> and <c>"v1.2.9"</c> before <c>"v1.2.10"</c>.
/// </summary>
/// <remarks>
/// <para>
/// Implements <c>IComparer&lt;string&gt;</c> and <c>IEqualityComparer&lt;string&gt;</c>, so an instance goes
/// into <c>OrderBy</c>, <c>Sort</c>, <c>SortedDictionary</c>, <c>HashSet</c>, <c>Distinct</c>, ... It deliberately
/// does not derive from <see cref="StringComparer"/>: that would hide <c>StringComparer.Ordinal</c> and inherit
/// <c>InvariantCulture</c>, <c>Create(...)</c> and friends that are not natural comparers.
/// <c>StringComparer.Natural</c> and <c>StringComparer.NaturalIgnoreCase</c> are shorthands for <see cref="Ordinal"/>
/// and <see cref="OrdinalIgnoreCase"/>.
/// </para>
/// <para>
/// Rules: <c>null</c> sorts first; digit runs of any length compare numerically without overflow (longer significant
/// run wins, then digit by digit); runs with equal value but different leading zeros (<c>"a1"</c> vs <c>"a01"</c>) are
/// only told apart when the rest of the text is equal, the one with fewer zeros first, so the order is total and
/// stable. <see cref="Equals(string, string)"/> is <c>true</c> exactly when <see cref="Compare(string, string)"/>
/// returns 0, and <see cref="GetHashCode(string)"/> hashes the normalized text (leading zeros stripped) so it agrees.
/// </para>
/// </remarks>
/// <example>
/// <c>new[] { "file10", "file2", "File1" }.OrderBy(x => x, NaturalStringComparer.OrdinalIgnoreCase)</c>
/// → <c>File1, file2, file10</c>.
/// </example>
public sealed class NaturalStringComparer : IComparer<string?>, IEqualityComparer<string?>
{
    private const int HashSeed = 17;
    private const int HashStep = 31;
    private const char ZeroDigit = '0';
    private const char NineDigit = '9';

    private readonly bool _ignoreCase;

    private NaturalStringComparer(StringComparison comparison)
    {
        _ignoreCase = comparison == StringComparison.OrdinalIgnoreCase;
    }

    /// <summary>Natural order, case-sensitive: <c>"B2"</c> sorts before <c>"a10"</c> (upper case first).</summary>
    public static NaturalStringComparer Ordinal { get; } = new NaturalStringComparer(StringComparison.Ordinal);

    /// <summary>Natural order, ignoring case: <c>"a10"</c> sorts before <c>"B2"</c>.</summary>
    public static NaturalStringComparer OrdinalIgnoreCase { get; } =
        new NaturalStringComparer(StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Compares two strings in natural order.
    /// </summary>
    /// <param name="x">The first string; <c>null</c> sorts first.</param>
    /// <param name="y">The second string; <c>null</c> sorts first.</param>
    /// <returns>
    /// Negative when <paramref name="x"/> comes first, positive when <paramref name="y"/> does, 0 when equal.
    /// </returns>
    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        int xIndex = 0;
        int yIndex = 0;
        int leadingZerosTieBreak = 0;

        while (xIndex < x.Length && yIndex < y.Length)
        {
            if (IsDigit(x[xIndex]) && IsDigit(y[yIndex]))
            {
                int result = CompareDigitRuns(x, ref xIndex, y, ref yIndex, ref leadingZerosTieBreak);
                if (result != 0)
                {
                    return result;
                }

                continue;
            }

            int charResult = CompareChars(x[xIndex], y[yIndex]);
            if (charResult != 0)
            {
                return charResult;
            }

            xIndex++;
            yIndex++;
        }

        int remaining = (x.Length - xIndex).CompareTo(y.Length - yIndex);
        return remaining != 0 ? remaining : leadingZerosTieBreak;
    }

    /// <summary>
    /// Returns whether two strings are equal in natural order (<see cref="Compare(string, string)"/> returns 0).
    /// </summary>
    /// <param name="x">The first string.</param>
    /// <param name="y">The second string.</param>
    /// <returns><c>true</c> when equal.</returns>
    public bool Equals(string? x, string? y)
    {
        return Compare(x, y) == 0;
    }

    /// <summary>
    /// Gets a hash code that agrees with <see cref="Equals(string, string)"/>: it hashes the text with the leading
    /// zeros of every digit run stripped (and, when ignoring case, upper-cased).
    /// </summary>
    /// <param name="obj">The string.</param>
    /// <returns>The hash code.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is <c>null</c>.</exception>
    public int GetHashCode(string? obj)
    {
        Check.NotNull(obj);

        int hash = HashSeed;
        int index = 0;
        while (index < obj.Length)
        {
            if (IsDigit(obj[index]))
            {
                SkipLeadingZeros(obj, ref index);
                int significantStart = index;
                SkipDigits(obj, ref index);

                if (index == significantStart)
                {
                    // The run is all zeros: it normalizes to a single "0".
                    hash = unchecked((hash * HashStep) + ZeroDigit);
                    continue;
                }

                for (int digit = significantStart; digit < index; digit++)
                {
                    hash = unchecked((hash * HashStep) + obj[digit]);
                }

                continue;
            }

            hash = unchecked((hash * HashStep) + NormalizeChar(obj[index]));
            index++;
        }

        return hash;
    }

    private static bool IsDigit(char character)
    {
        return character >= ZeroDigit && character <= NineDigit;
    }

    private static void SkipLeadingZeros(string text, ref int index)
    {
        while (index < text.Length && text[index] == ZeroDigit)
        {
            index++;
        }
    }

    private static void SkipDigits(string text, ref int index)
    {
        while (index < text.Length && IsDigit(text[index]))
        {
            index++;
        }
    }

    private static int CompareDigitRuns(
        string x,
        ref int xIndex,
        string y,
        ref int yIndex,
        ref int leadingZerosTieBreak)
    {
        int xRunStart = xIndex;
        SkipLeadingZeros(x, ref xIndex);
        int xZeros = xIndex - xRunStart;

        int yRunStart = yIndex;
        SkipLeadingZeros(y, ref yIndex);
        int yZeros = yIndex - yRunStart;

        int xStart = xIndex;
        SkipDigits(x, ref xIndex);
        int xLength = xIndex - xStart;

        int yStart = yIndex;
        SkipDigits(y, ref yIndex);
        int yLength = yIndex - yStart;

        // Without leading zeros, more digits means a bigger number; same length compares digit by digit.
        if (xLength != yLength)
        {
            return xLength.CompareTo(yLength);
        }

        for (int offset = 0; offset < xLength; offset++)
        {
            int digitResult = x[xStart + offset].CompareTo(y[yStart + offset]);
            if (digitResult != 0)
            {
                return digitResult;
            }
        }

        if (leadingZerosTieBreak == 0 && xZeros != yZeros)
        {
            leadingZerosTieBreak = xZeros.CompareTo(yZeros);
        }

        return 0;
    }

    private int CompareChars(char x, char y)
    {
        return NormalizeChar(x).CompareTo(NormalizeChar(y));
    }

    private char NormalizeChar(char character)
    {
        return _ignoreCase ? char.ToUpperInvariant(character) : character;
    }
}

/// <summary>Extension members for <see cref="StringComparer"/>.</summary>
public static class StringComparerExtensions
{
    /// <summary>Natural-order comparers, so <c>StringComparer.Natural</c> reads like the built-in ones.</summary>
    extension(StringComparer)
    {
        /// <summary>Natural order, case-sensitive: "file2" sorts before "file10".</summary>
        public static NaturalStringComparer Natural => NaturalStringComparer.Ordinal;

        /// <summary>Natural order, ignoring case.</summary>
        public static NaturalStringComparer NaturalIgnoreCase => NaturalStringComparer.OrdinalIgnoreCase;
    }
}
