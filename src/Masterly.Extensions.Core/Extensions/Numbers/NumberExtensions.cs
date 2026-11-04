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
    /// Rounds to the nearest multiple of <paramref name="step"/>, halves away from zero: prices to 0.05.
    /// For whole quantities (packs of 6) use the <see cref="RoundTo(int, int)"/> overload.
    /// The result is the exact nearest multiple of the step whenever that multiple fits in a <see cref="decimal"/>,
    /// including values near <see cref="decimal.MaxValue"/>. A multiple that needs more than the 28-29 significant
    /// digits a decimal holds (a step with many digits, or a huge value with a fractional step) cannot be
    /// represented, so the closest decimal to it is returned.
    /// </summary>
    /// <example><c>19.97m.RoundTo(0.05m)</c> → <c>19.95</c>; <c>17m.RoundTo(5m)</c> → <c>15</c></example>
    /// <param name="value">The value.</param>
    /// <param name="step">The multiple to round to. Must be positive.</param>
    /// <returns>The rounded value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is zero or negative.</exception>
    /// <exception cref="OverflowException">
    /// The nearest multiple is outside the <see cref="decimal"/> range
    /// (for example <c>decimal.MaxValue.RoundTo(10m)</c>).
    /// </exception>
    public static decimal RoundTo(this decimal value, decimal step)
    {
        if (step <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be positive.");
        }

        // No value / step: that quotient can overflow, and it keeps only 28-29 significant digits, so for a huge
        // value it can round across a half and pick the neighbouring multiple. The remainder is exact, and so is the
        // adjustment to the nearest multiple (it is never larger than the remainder). That leaves one rounding:
        // value + adjustment is exact whenever the result fits in a decimal.
        decimal remainder = value % step;
        decimal distance = Math.Abs(remainder);
        decimal adjustment = -remainder;
        if (distance >= step - distance)
        {
            adjustment = remainder < 0 ? -step - remainder : step - remainder;
        }

        decimal rounded = value + adjustment;

        // The sum keeps the value's decimals (19.974 → 19.950); trim to the step's decimals (19.95) when that
        // leaves the value unchanged.
        decimal trimmed = Math.Round(rounded, ScaleOf(step));
        return trimmed == rounded ? trimmed : rounded;
    }

    /// <summary>
    /// Rounds to the nearest multiple of <paramref name="step"/>, halves away from zero: quantities to packs of 6.
    /// </summary>
    /// <example>
    /// <c>17.RoundTo(6)</c> → <c>18</c>; <c>15.RoundTo(10)</c> → <c>20</c>; <c>(-15).RoundTo(10)</c> → <c>-20</c>
    /// </example>
    /// <param name="value">The value.</param>
    /// <param name="step">The multiple to round to. Must be positive.</param>
    /// <returns>The rounded value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is zero or negative.</exception>
    /// <exception cref="OverflowException">
    /// The nearest multiple is outside the <see cref="int"/> range (for example <c>int.MaxValue.RoundTo(10)</c>).
    /// </exception>
    public static int RoundTo(this int value, int step)
    {
        // The long overload cannot overflow for int inputs; only the narrowing back to int can.
        return checked((int)((long)value).RoundTo(step));
    }

    /// <summary>
    /// Rounds to the nearest multiple of <paramref name="step"/>, halves away from zero.
    /// </summary>
    /// <example><c>1_234_567L.RoundTo(1000L)</c> → <c>1_235_000</c></example>
    /// <param name="value">The value.</param>
    /// <param name="step">The multiple to round to. Must be positive.</param>
    /// <returns>The rounded value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is zero or negative.</exception>
    /// <exception cref="OverflowException">
    /// The nearest multiple is outside the <see cref="long"/> range (for example <c>long.MaxValue.RoundTo(10L)</c>).
    /// </exception>
    public static long RoundTo(this long value, long step)
    {
        if (step <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be positive.");
        }

        long remainder = value % step;
        long roundedTowardZero = value - remainder;
        long distance = Math.Abs(remainder);
        if (distance < step - distance)
        {
            return roundedTowardZero;
        }

        return remainder < 0 ? checked(roundedTowardZero - step) : checked(roundedTowardZero + step);
    }

    /// <summary>
    /// Rounds to the nearest multiple of <paramref name="step"/>, halves away from zero.
    /// Prefer the <see cref="decimal"/> overload for money: binary floating point cannot represent 0.05 exactly.
    /// Huge values and tiny steps such as <see cref="double.Epsilon"/> do not overflow: the result is infinite only
    /// when the nearest multiple is too large in magnitude for a double
    /// (for example <c>double.MaxValue.RoundTo(1e308)</c> is <see cref="double.PositiveInfinity"/>).
    /// NaN and infinite values are returned unchanged.
    /// </summary>
    /// <example><c>17.5.RoundTo(5.0)</c> → <c>20</c>; <c>1e308.RoundTo(0.5)</c> → <c>1e308</c></example>
    /// <param name="value">The value.</param>
    /// <param name="step">The multiple to round to. Must be positive.</param>
    /// <returns>The rounded value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is not a positive number.</exception>
    public static double RoundTo(this double value, double step)
    {
        if (!(step > 0) || double.IsInfinity(step))
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be a positive number.");
        }

        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value;
        }

        double rounded = Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
        return double.IsInfinity(rounded) ? RoundToByRemainder(value, step) : rounded;
    }

    // The quotient value / step (or its product with step) overflowed although value is finite. The remainder is
    // exact in IEEE 754 and smaller than step, so value - remainder is the multiple toward zero and one more step
    // away from zero is the other candidate; each sum is rounded once, to the double closest to that multiple, and
    // overflows to infinity only when the multiple itself is beyond the double range.
    private static double RoundToByRemainder(double value, double step)
    {
        double remainder = value % step;
        double distance = Math.Abs(remainder);
        if (distance < step - distance)
        {
            return value - remainder;
        }

        return remainder < 0 ? value - (step + remainder) : value + (step - remainder);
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

    private static int ScaleOf(decimal number)
    {
#if NET7_0_OR_GREATER
        return number.Scale;
#else
        // The scale is stored in bits 16-23 of the flags word (decimal.GetBits(...)[3]).
        const int FlagsIndex = 3;
        const int ScaleShift = 16;
        const int ScaleMask = 0xFF;
        return (decimal.GetBits(number)[FlagsIndex] >> ScaleShift) & ScaleMask;
#endif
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
