using System.Globalization;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for formatting numbers for people.
/// </summary>
public static class NumberExtensions
{
    private const int BytesPerUnit = 1024;
    private const int MaxDecimals = 15;
    private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB", "PB", "EB" };

    /// <summary>
    /// Formats the number as an English ordinal: 1st, 2nd, 3rd, 4th, 11th, 12th, 13th, 21st, 112th, ...
    /// </summary>
    /// <param name="number">The number. Negative numbers keep their sign ("-1st").</param>
    /// <returns>The ordinal text.</returns>
    public static string ToOrdinal(this int number)
    {
        long absolute = Math.Abs((long)number);
        string suffix = (absolute % 100) switch
        {
            11 or 12 or 13 => "th",
            _ => (absolute % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th",
            },
        };

        return $"{number.ToString(CultureInfo.InvariantCulture)}{suffix}";
    }

    /// <summary>
    /// Formats a byte count as a readable size using 1024-based units: 0 B, 512 B, 1.5 KB, 3.2 GB, ...
    /// </summary>
    /// <example><c>1536L.ToFileSize()</c> returns <c>"1.5 KB"</c>.</example>
    /// <param name="bytes">The size in bytes. Negative sizes keep their sign.</param>
    /// <param name="decimals">The maximum number of decimals (trailing zeros are dropped).</param>
    /// <returns>The formatted size, using the invariant culture.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimals"/> is not between 0 and 15.</exception>
    public static string ToFileSize(this long bytes, int decimals = 1)
    {
        Check.InRange(decimals, 0, MaxDecimals);

        double size = Math.Abs((double)bytes);
        int unitIndex = 0;
        while (size >= BytesPerUnit && unitIndex < SizeUnits.Length - 1)
        {
            size /= BytesPerUnit;
            unitIndex++;
        }

        string format = decimals == 0 ? "0" : $"0.{new string('#', decimals)}";
        string sign = bytes < 0 ? "-" : string.Empty;
        return $"{sign}{size.ToString(format, CultureInfo.InvariantCulture)} {SizeUnits[unitIndex]}";
    }
}
