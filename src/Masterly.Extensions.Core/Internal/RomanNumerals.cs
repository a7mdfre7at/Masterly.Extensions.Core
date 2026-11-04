using System;
using System.Text;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Converts between integers (1 to 3999) and standard Roman numerals.
/// </summary>
internal static class RomanNumerals
{
    public const int MinValue = 1;
    public const int MaxValue = 3999;

    private static readonly (int Value, string Symbol)[] Numerals =
    {
        (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
        (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
    };

    public static string ToRoman(int number)
    {
        StringBuilder roman = new StringBuilder();
        int remaining = number;

        foreach ((int value, string symbol) in Numerals)
        {
            while (remaining >= value)
            {
                roman.Append(symbol);
                remaining -= value;
            }
        }

        return roman.ToString();
    }

    public static int Parse(string roman)
    {
        string upper = roman.Trim().ToUpperInvariant();
        int position = 0;
        int total = 0;

        foreach ((int value, string symbol) in Numerals)
        {
            while (string.CompareOrdinal(upper, position, symbol, 0, symbol.Length) == 0)
            {
                total += value;
                position += symbol.Length;
            }
        }

        // Re-encoding rejects non-standard forms such as "IIII" or "VX" that the greedy scan would accept.
        bool isCanonical = position == upper.Length && total >= MinValue && total <= MaxValue && ToRoman(total) == upper;
        if (!isCanonical)
        {
            throw new FormatException($"'{roman}' is not a valid Roman numeral between I and MMMCMXCIX.");
        }

        return total;
    }
}
