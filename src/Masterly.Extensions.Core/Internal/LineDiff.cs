using System;
using System.Collections.Generic;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Line-by-line diff based on the longest common subsequence. Common leading and trailing lines are matched
/// first, so typical edits to large texts stay cheap. If the changed middle is too large for the LCS table,
/// it is reported as all removed then all added — still correct, just not minimal.
/// </summary>
internal static class LineDiff
{
    public const char Unchanged = ' ';
    public const char Removed = '-';
    public const char Added = '+';

    private const long MaxTableCells = 16_000_000;

    public static List<(char Kind, string Line)> Compute(string[] oldLines, string[] newLines)
    {
        int prefix = 0;
        while (prefix < oldLines.Length && prefix < newLines.Length && oldLines[prefix] == newLines[prefix])
        {
            prefix++;
        }

        int suffix = 0;
        while (suffix < oldLines.Length - prefix && suffix < newLines.Length - prefix
            && oldLines[oldLines.Length - 1 - suffix] == newLines[newLines.Length - 1 - suffix])
        {
            suffix++;
        }

        List<(char Kind, string Line)> result = new List<(char Kind, string Line)>();
        AddRange(result, Unchanged, oldLines, 0, prefix);
        DiffMiddle(result, oldLines, newLines, prefix, oldLines.Length - suffix, newLines.Length - suffix);
        AddRange(result, Unchanged, oldLines, oldLines.Length - suffix, oldLines.Length);
        return result;
    }

    private static void DiffMiddle(
        List<(char Kind, string Line)> result,
        string[] oldLines,
        string[] newLines,
        int start,
        int oldEnd,
        int newEnd)
    {
        int oldCount = oldEnd - start;
        int newCount = newEnd - start;
        if ((long)(oldCount + 1) * (newCount + 1) > MaxTableCells)
        {
            AddRange(result, Removed, oldLines, start, oldEnd);
            AddRange(result, Added, newLines, start, newEnd);
            return;
        }

        int[,] lcs = BuildLcsTable(oldLines, newLines, start, oldCount, newCount);
        Walk(result, lcs, oldLines, newLines, start, oldCount, newCount);
    }

    // lcs[i, j] = length of the longest common subsequence of old[i..] and new[j..] (within the middle part).
    private static int[,] BuildLcsTable(string[] oldLines, string[] newLines, int start, int oldCount, int newCount)
    {
        int[,] lcs = new int[oldCount + 1, newCount + 1];
        for (int i = oldCount - 1; i >= 0; i--)
        {
            for (int j = newCount - 1; j >= 0; j--)
            {
                lcs[i, j] = oldLines[start + i] == newLines[start + j]
                    ? lcs[i + 1, j + 1] + 1
                    : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        return lcs;
    }

    private static void Walk(
        List<(char Kind, string Line)> result,
        int[,] lcs,
        string[] oldLines,
        string[] newLines,
        int start,
        int oldCount,
        int newCount)
    {
        int i = 0;
        int j = 0;
        while (i < oldCount || j < newCount)
        {
            if (i < oldCount && j < newCount && oldLines[start + i] == newLines[start + j])
            {
                result.Add((Unchanged, oldLines[start + i++]));
                j++;
            }
            else if (j < newCount && (i == oldCount || lcs[i, j + 1] > lcs[i + 1, j]))
            {
                result.Add((Added, newLines[start + j++]));
            }
            else
            {
                result.Add((Removed, oldLines[start + i++]));
            }
        }
    }

    private static void AddRange(List<(char Kind, string Line)> result, char kind, string[] lines, int from, int to)
    {
        for (int index = from; index < to; index++)
        {
            result.Add((kind, lines[index]));
        }
    }
}
