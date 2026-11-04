using System.Globalization;
using System.Text.RegularExpressions;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const int CompactGroupSize = 1000;

    /// <summary>
    /// Reads a shortened number back: "1.3M" → 1_300_000, "2k" → 2_000, "3.5B" → 3_500_000_000, "1,250" → 1250,
    /// "12 K" → 12_000. The reverse of <c>ToCompactString()</c>; suffixes K, M, B, T, Qa (10^15) and Qi (10^18),
    /// case-insensitive, with optional spaces and sign. The result is rounded to the nearest whole number.
    /// </summary>
    /// <example><c>"1.3M".FromCompactString()</c> returns <c>1300000</c>.</example>
    /// <param name="text">The compact text; the decimal separator is '.' and the group separator ','.</param>
    /// <returns>The number.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a compact number.</exception>
    /// <exception cref="OverflowException">The number does not fit in a <see cref="long"/>.</exception>
    public static long FromCompactString(this string text)
    {
        Check.NotNull(text);

        Match match = TextPatterns.MatchCompactNumber(text);
        int scale = match.Success ? FindCompactScale(match.Groups["suffix"].Value) : -1;
        if (scale < 0)
        {
            throw new FormatException(
                $"'{text}' is not a compact number. Use forms like \"1.3M\", \"2k\" or \"1,250\".");
        }

        NumberStyles styles =
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands;
        decimal value = decimal.Parse(match.Groups["value"].Value, styles, CultureInfo.InvariantCulture);
        for (int i = 0; i < scale; i++)
        {
            value *= CompactGroupSize;
        }

        return checked((long)Math.Round(value, MidpointRounding.AwayFromZero));
    }

    private static int FindCompactScale(string suffix)
    {
        return Array.FindIndex(
            NumberExtensions.CompactSuffixes,
            known => string.Equals(known, suffix, StringComparison.OrdinalIgnoreCase));
    }
}
