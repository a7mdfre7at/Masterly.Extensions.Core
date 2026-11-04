using System.Collections.Generic;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Small arithmetic helpers: parity, percentages, digits, ordinal words and linear rescaling.
/// </summary>
public static partial class NumberExtensions
{
    private const int DecimalBase = 10;
    private const int PercentScale = 100;

    private static readonly Dictionary<string, string> IrregularOrdinalWords = new Dictionary<string, string>(
        StringComparer.Ordinal)
    {
        ["one"] = "first",
        ["two"] = "second",
        ["three"] = "third",
        ["five"] = "fifth",
        ["eight"] = "eighth",
        ["nine"] = "ninth",
        ["twelve"] = "twelfth",
    };

    /// <summary>Checks whether the number is even. Zero is even.</summary>
    /// <param name="value">The number.</param>
    /// <returns><c>true</c> for even numbers.</returns>
    public static bool IsEven(this int value) => (value & 1) == 0;

    /// <summary>Checks whether the number is odd. Negative odd numbers count too.</summary>
    /// <param name="value">The number.</param>
    /// <returns><c>true</c> for odd numbers.</returns>
    public static bool IsOdd(this int value) => (value & 1) != 0;

    /// <summary>Checks whether the number is even. Zero is even.</summary>
    /// <param name="value">The number.</param>
    /// <returns><c>true</c> for even numbers.</returns>
    public static bool IsEven(this long value) => (value & 1) == 0;

    /// <summary>Checks whether the number is odd. Negative odd numbers count too.</summary>
    /// <param name="value">The number.</param>
    /// <returns><c>true</c> for odd numbers.</returns>
    public static bool IsOdd(this long value) => (value & 1) != 0;

    /// <summary>
    /// Gets which percentage of <paramref name="total"/> the value is: <c>25.PercentOf(200)</c> → <c>12.5</c>.
    /// </summary>
    /// <param name="value">The part.</param>
    /// <param name="total">The whole. Must not be zero.</param>
    /// <returns><c>value / total * 100</c>, not rounded.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="total"/> is zero.</exception>
    public static double PercentOf(this int value, int total)
    {
        if (total == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(total), total, "The total must not be zero.");
        }

        return (double)value / total * PercentScale;
    }

    /// <summary>
    /// Gets which percentage of <paramref name="total"/> the value is: <c>12.5m.PercentOf(50m)</c> → <c>25</c>.
    /// </summary>
    /// <param name="value">The part.</param>
    /// <param name="total">The whole. Must not be zero.</param>
    /// <returns><c>value / total * 100</c>, not rounded.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="total"/> is zero.</exception>
    public static decimal PercentOf(this decimal value, decimal total)
    {
        if (total == 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(total), total, "The total must not be zero.");
        }

        return value / total * PercentScale;
    }

    /// <summary>
    /// Gets which percentage of <paramref name="total"/> the value is: <c>0.5.PercentOf(2.0)</c> → <c>25</c>.
    /// </summary>
    /// <param name="value">The part.</param>
    /// <param name="total">The whole. Must not be zero.</param>
    /// <returns><c>value / total * 100</c>, not rounded.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="total"/> is zero.</exception>
    public static double PercentOf(this double value, double total)
    {
        if (total == 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(total), total, "The total must not be zero.");
        }

        return value / total * PercentScale;
    }

    /// <summary>
    /// Writes the number as an English ordinal in words: 1 → "first", 12 → "twelfth", 21 → "twenty-first",
    /// 100 → "one hundredth", 101 → "one hundred first". Compare <see cref="ToOrdinal(int)"/> ("21st") and
    /// <see cref="ToWords(int)"/> ("twenty-one").
    /// </summary>
    /// <param name="number">The number, zero ("zeroth") or positive.</param>
    /// <returns>The ordinal in words.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="number"/> is negative.</exception>
    public static string ToOrdinalWords(this int number)
    {
        Check.NotNegative(number);

        string cardinal = number.ToWords();
        int lastWordStart = Math.Max(cardinal.LastIndexOf(' '), cardinal.LastIndexOf('-')) + 1;
        string lastWord = cardinal.Substring(lastWordStart);

        return $"{cardinal.Substring(0, lastWordStart)}{ToOrdinalWord(lastWord)}";
    }

    /// <summary>
    /// Gets the decimal digits of the number, most significant first, ignoring the sign: 1234 → [1, 2, 3, 4].
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The digits; <c>[0]</c> for zero.</returns>
    public static IReadOnlyList<int> Digits(this int value)
    {
        return ((long)value).Digits();
    }

    /// <summary>
    /// Gets the decimal digits of the number, most significant first, ignoring the sign: 1234L → [1, 2, 3, 4].
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The digits; <c>[0]</c> for zero.</returns>
    public static IReadOnlyList<int> Digits(this long value)
    {
        // Computed as ulong so long.MinValue has a magnitude too.
        ulong magnitude = value < 0 ? (ulong)(-(value + 1)) + 1 : (ulong)value;
        List<int> digits = new List<int>();

        do
        {
            digits.Add((int)(magnitude % DecimalBase));
            magnitude /= DecimalBase;
        }
        while (magnitude > 0);

        digits.Reverse();
        return digits;
    }

    /// <summary>Adds up the decimal digits of the number, ignoring the sign: 1234 → 10, -99 → 18.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The sum of the digits.</returns>
    public static int DigitSum(this int value)
    {
        return ((long)value).DigitSum();
    }

    /// <summary>Adds up the decimal digits of the number, ignoring the sign: 1234L → 10.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The sum of the digits.</returns>
    public static int DigitSum(this long value)
    {
        int sum = 0;
        foreach (int digit in value.Digits())
        {
            sum += digit;
        }

        return sum;
    }

    /// <summary>
    /// Maps the value linearly from one range to another: <c>0.5.Rescale(0, 1, 0, 100)</c> → <c>50</c>,
    /// <c>celsius.Rescale(0, 100, 32, 212)</c> → Fahrenheit. Values outside the source range are extrapolated;
    /// follow with <c>Clamp</c> to limit them.
    /// </summary>
    /// <param name="value">The value in the source range.</param>
    /// <param name="fromMin">The source value that maps to <paramref name="toMin"/>.</param>
    /// <param name="fromMax">The source value that maps to <paramref name="toMax"/>.</param>
    /// <param name="toMin">The start of the target range.</param>
    /// <param name="toMax">The end of the target range.</param>
    /// <returns>The value in the target range.</returns>
    /// <exception cref="ArgumentException"><paramref name="fromMin"/> equals <paramref name="fromMax"/>.</exception>
    public static double Rescale(this double value, double fromMin, double fromMax, double toMin, double toMax)
    {
        if (fromMin == fromMax)
        {
            throw new ArgumentException(
                "The source range must not be empty (fromMin equals fromMax).",
                nameof(fromMax));
        }

        return toMin + ((value - fromMin) * (toMax - toMin) / (fromMax - fromMin));
    }

    private static string ToOrdinalWord(string cardinalWord)
    {
        if (IrregularOrdinalWords.TryGetValue(cardinalWord, out string? irregular))
        {
            return irregular;
        }

        return cardinalWord.EndsWith("y", StringComparison.Ordinal)
            ? $"{cardinalWord.Substring(0, cardinalWord.Length - 1)}ieth"
            : $"{cardinalWord}th";
    }
}
