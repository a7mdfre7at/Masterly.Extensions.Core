using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtentions
{
    /// <summary>
    /// Counts the single-character edits (insert, delete, replace) needed to turn one string into the other.
    /// </summary>
    /// <example><c>"kitten".LevenshteinDistance("sitting")</c> returns <c>3</c>.</example>
    /// <param name="str">The first string.</param>
    /// <param name="other">The second string.</param>
    /// <param name="ignoreCase"><c>true</c> to compare characters ignoring case (invariant).</param>
    /// <returns>The edit distance, 0 when the strings are equal.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> or <paramref name="other"/> is <c>null</c>.</exception>
    public static int LevenshteinDistance(this string str, string other, bool ignoreCase = false)
    {
        Check.NotNull(str);
        Check.NotNull(other);

        string source = ignoreCase ? str.ToUpperInvariant() : str;
        string target = ignoreCase ? other.ToUpperInvariant() : other;

        if (source.Length < target.Length)
        {
            (source, target) = (target, source);
        }

        // Two rows are enough: memory is O(length of the shorter string).
        int[] previousRow = new int[target.Length + 1];
        int[] currentRow = new int[target.Length + 1];

        for (int j = 0; j <= target.Length; j++)
        {
            previousRow[j] = j;
        }

        for (int i = 1; i <= source.Length; i++)
        {
            currentRow[0] = i;
            for (int j = 1; j <= target.Length; j++)
            {
                int substitutionCost = source[i - 1] == target[j - 1] ? 0 : 1;
                currentRow[j] = Math.Min(
                    Math.Min(currentRow[j - 1] + 1, previousRow[j] + 1),
                    previousRow[j - 1] + substitutionCost);
            }

            (previousRow, currentRow) = (currentRow, previousRow);
        }

        return previousRow[target.Length];
    }

    /// <summary>
    /// Scores how alike two strings are, from 0.0 (nothing in common) to 1.0 (identical).
    /// Based on <see cref="LevenshteinDistance"/>; handy for "did you mean ...?" suggestions.
    /// </summary>
    /// <example><c>"color".Similarity("colour")</c> returns about <c>0.83</c>.</example>
    /// <param name="str">The first string.</param>
    /// <param name="other">The second string.</param>
    /// <param name="ignoreCase"><c>true</c> to compare characters ignoring case (invariant).</param>
    /// <returns>A score between 0.0 and 1.0. Two empty strings score 1.0.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> or <paramref name="other"/> is <c>null</c>.</exception>
    public static double Similarity(this string str, string other, bool ignoreCase = false)
    {
        Check.NotNull(str);
        Check.NotNull(other);

        int longestLength = Math.Max(str.Length, other.Length);
        if (longestLength == 0)
        {
            return 1.0;
        }

        return 1.0 - ((double)str.LevenshteinDistance(other, ignoreCase) / longestLength);
    }
}
