using System.Collections.Generic;
using System.Globalization;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for formatting numbers for people.
/// </summary>
/// <remarks>
/// C# does not widen the receiver of an extension method, so methods that make sense for both
/// <see cref="int"/> and <see cref="long"/> have an overload for each (<c>bytes.Length.ToFileSize()</c> works).
/// </remarks>
public static partial class NumberExtensions
{
    private const int BytesPerUnit = 1024;
    private const int DefaultDecimals = 1;
    private const int MaxDecimals = 15;
    private const int GroupSize = 1000;
    private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB", "PB", "EB" };
    internal static readonly string[] CompactSuffixes = { string.Empty, "K", "M", "B", "T", "Qa", "Qi" };

    private static readonly string[] SmallNumberWords =
    {
        "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten",
        "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen",
    };

    private static readonly string[] TensWords =
    {
        string.Empty, string.Empty, "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety",
    };

    private static readonly string[] ScaleWords =
    {
        string.Empty, "thousand", "million", "billion", "trillion", "quadrillion", "quintillion",
    };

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
    /// Formats a byte count as a readable size using 1024-based units, with one decimal: 0 B, 512 B, 1.5 KB, 3.2 GB.
    /// </summary>
    /// <example><c>1536L.ToFileSize()</c> returns <c>"1.5 KB"</c>.</example>
    /// <param name="bytes">The size in bytes. Negative sizes keep their sign.</param>
    /// <returns>The formatted size, using the invariant culture.</returns>
    public static string ToFileSize(this long bytes)
    {
        return bytes.ToFileSize(DefaultDecimals);
    }

    /// <summary>
    /// Formats a byte count as a readable size using 1024-based units: 0 B, 512 B, 1.5 KB, 3.25 GB.
    /// </summary>
    /// <param name="bytes">The size in bytes. Negative sizes keep their sign.</param>
    /// <param name="decimals">The maximum number of decimals (trailing zeros are dropped).</param>
    /// <returns>The formatted size, using the invariant culture.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimals"/> is not between 0 and 15.</exception>
    public static string ToFileSize(this long bytes, int decimals)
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

    /// <summary>
    /// Formats a byte count as a readable size with one decimal: <c>bytes.Length.ToFileSize()</c>.
    /// </summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The formatted size, using the invariant culture.</returns>
    public static string ToFileSize(this int bytes)
    {
        return ((long)bytes).ToFileSize(DefaultDecimals);
    }

    /// <summary>
    /// Formats a byte count as a readable size.
    /// </summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <param name="decimals">The maximum number of decimals (trailing zeros are dropped).</param>
    /// <returns>The formatted size, using the invariant culture.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimals"/> is not between 0 and 15.</exception>
    public static string ToFileSize(this int bytes, int decimals)
    {
        return ((long)bytes).ToFileSize(decimals);
    }

    /// <summary>
    /// Shortens a large number for dashboards and badges: 950 → "950", 1500 → "1.5K", 1_250_000 → "1.3M",
    /// 3_000_000_000 → "3B". One decimal at most, rounded; uses the invariant culture.
    /// </summary>
    /// <param name="number">The number. Negative numbers keep their sign.</param>
    /// <returns>The compact text.</returns>
    public static string ToCompactString(this int number)
    {
        return ((long)number).ToCompactString();
    }

    /// <summary>
    /// Shortens a large number: 1500 → "1.5K", 1_250_000 → "1.3M", 3_000_000_000 → "3B", 4e12 → "4T".
    /// Suffixes: K, M, B, T, Qa (10^15), Qi (10^18).
    /// </summary>
    /// <param name="number">The number. Negative numbers keep their sign.</param>
    /// <returns>The compact text.</returns>
    public static string ToCompactString(this long number)
    {
        decimal value = Math.Abs((decimal)number);
        int unitIndex = 0;

        while (unitIndex < CompactSuffixes.Length - 1 && RoundOneDecimal(value) >= GroupSize)
        {
            value /= GroupSize;
            unitIndex++;
        }

        string sign = number < 0 ? "-" : string.Empty;
        string digits = RoundOneDecimal(value).ToString("0.#", CultureInfo.InvariantCulture);
        return $"{sign}{digits}{CompactSuffixes[unitIndex]}";
    }

    /// <summary>
    /// Writes the number as a standard Roman numeral: 2024 → "MMXXIV". Reverse it with <c>FromRoman()</c>.
    /// </summary>
    /// <param name="number">The number, from 1 to 3999.</param>
    /// <returns>The Roman numeral in upper case.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="number"/> is outside 1–3999.</exception>
    public static string ToRoman(this int number)
    {
        Check.InRange(number, RomanNumerals.MinValue, RomanNumerals.MaxValue);

        return RomanNumerals.ToRoman(number);
    }

    /// <summary>
    /// Writes the number in English words: 123 → "one hundred twenty-three", -5 → "minus five".
    /// Useful for cheques, invoices and accessibility text.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The number in words.</returns>
    public static string ToWords(this int number)
    {
        return ((long)number).ToWords();
    }

    /// <summary>
    /// Writes the number in English words, up to the quintillions: 1_000_001 → "one million one".
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The number in words.</returns>
    public static string ToWords(this long number)
    {
        if (number == 0)
        {
            return SmallNumberWords[0];
        }

        // Computed as ulong so long.MinValue has a magnitude too.
        ulong magnitude = number < 0 ? (ulong)(-(number + 1)) + 1 : (ulong)number;
        string words = MagnitudeToWords(magnitude);

        return number < 0 ? $"minus {words}" : words;
    }

    private static decimal RoundOneDecimal(decimal value)
    {
        return Math.Round(value, 1, MidpointRounding.AwayFromZero);
    }

    private static string MagnitudeToWords(ulong magnitude)
    {
        List<string> groups = new List<string>();
        ulong remaining = magnitude;

        for (int scale = 0; remaining > 0; scale++)
        {
            int group = (int)(remaining % GroupSize);
            if (group > 0)
            {
                string scaleWord = scale == 0 ? string.Empty : $" {ScaleWords[scale]}";
                groups.Insert(0, $"{GroupToWords(group)}{scaleWord}");
            }

            remaining /= GroupSize;
        }

        return string.Join(" ", groups);
    }

    private static string GroupToWords(int group)
    {
        int hundreds = group / 100;
        int rest = group % 100;
        List<string> parts = new List<string>();

        if (hundreds > 0)
        {
            parts.Add($"{SmallNumberWords[hundreds]} hundred");
        }

        if (rest >= SmallNumberWords.Length)
        {
            string units = rest % 10 == 0 ? string.Empty : $"-{SmallNumberWords[rest % 10]}";
            parts.Add($"{TensWords[rest / 10]}{units}");
        }
        else if (rest > 0)
        {
            parts.Add(SmallNumberWords[rest]);
        }

        return string.Join(" ", parts);
    }
}
