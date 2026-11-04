using System.Globalization;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class NumberExtensions
{
    private const int DefaultMaxDenominator = 1000;
    private const int DecimalRadix = 10;
    private const string ZeroText = "0";

    /// <summary>
    /// Writes the number as a mixed fraction with a denominator of at most 1000: 0.75 → "3/4", 1.75 → "1 3/4",
    /// 0.3333 → "1/3", 3.14159 → "3 16/113". The closest fraction wins; whole numbers have no fraction part.
    /// </summary>
    /// <example>
    /// <c>2.5.ToFraction()</c> returns <c>"2 1/2"</c>; <c>(-0.5).ToFraction()</c> returns <c>"-1/2"</c>.
    /// </example>
    /// <param name="value">The number. Negative numbers keep their sign.</param>
    /// <returns>The fraction text, using the invariant culture.</returns>
    /// <exception cref="ArgumentException"><paramref name="value"/> is NaN or infinite.</exception>
    public static string ToFraction(this double value)
    {
        return value.ToFraction(DefaultMaxDenominator);
    }

    /// <summary>
    /// Writes the number as a mixed fraction whose denominator is at most <paramref name="maxDenominator"/>, choosing
    /// the closest such fraction (Stern–Brocot search): 3.14159 → "3 16/113" with 1000, "3 1/7" with 10.
    /// </summary>
    /// <example>
    /// <c>0.3333.ToFraction(10)</c> returns <c>"1/3"</c>; <c>0.9999.ToFraction(10)</c> rounds to <c>"1"</c>.
    /// </example>
    /// <param name="value">The number. Negative numbers keep their sign.</param>
    /// <param name="maxDenominator">The largest denominator allowed; 1 rounds to a whole number.</param>
    /// <returns>The fraction text in lowest terms, using the invariant culture.</returns>
    /// <exception cref="ArgumentException"><paramref name="value"/> is NaN or infinite.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDenominator"/> is less than 1.</exception>
    public static string ToFraction(this double value, int maxDenominator)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentException("Value must be a finite number.", nameof(value));
        }

        Check.Positive(maxDenominator);

        double magnitude = Math.Abs(value);
        double whole = Math.Floor(magnitude);

        // The fraction part is in [0, 1), so the conversion cannot overflow; it rounds to 15 significant digits,
        // which also tidies binary noise such as 0.1 + 0.2.
        (long numerator, long denominator) = ClosestFraction((decimal)(magnitude - whole), maxDenominator);
        if (numerator == denominator)
        {
            whole++;
            numerator = 0;
        }

        return RenderFraction(value < 0, whole.ToString("0", CultureInfo.InvariantCulture), numerator, denominator);
    }

    /// <inheritdoc cref="ToFraction(double)"/>
    public static string ToFraction(this decimal value)
    {
        return value.ToFraction(DefaultMaxDenominator);
    }

    /// <inheritdoc cref="ToFraction(double, int)"/>
    public static string ToFraction(this decimal value, int maxDenominator)
    {
        Check.Positive(maxDenominator);

        decimal magnitude = Math.Abs(value);
        decimal whole = decimal.Truncate(magnitude);

        (long numerator, long denominator) = ClosestFraction(magnitude - whole, maxDenominator);
        if (numerator == denominator)
        {
            whole++;
            numerator = 0;
        }

        return RenderFraction(value < 0, whole.ToString("0", CultureInfo.InvariantCulture), numerator, denominator);
    }

    /// <summary>
    /// Finds the fraction closest to <paramref name="fraction"/> (in [0, 1)) with a denominator of at most
    /// <paramref name="maxDenominator"/>, walking the continued-fraction convergents the way Python's
    /// <c>Fraction.limit_denominator</c> does. Convergents and semiconvergents are already in lowest terms.
    /// </summary>
    private static (long Numerator, long Denominator) ClosestFraction(decimal fraction, int maxDenominator)
    {
        if (fraction == 0)
        {
            return (0, 1);
        }

        // Exact rational n / d with d a power of ten; the Euclid steps below are then exact decimal arithmetic.
        decimal n = fraction;
        decimal d = 1;
        while (n != decimal.Truncate(n))
        {
            n *= DecimalRadix;
            d *= DecimalRadix;
        }

        long p0 = 0;
        long q0 = 1;
        long p1 = 1;
        long q1 = 0;
        while (d != 0)
        {
            decimal remainder = n % d;
            decimal quotient = (n - remainder) / d;
            decimal q2 = q0 + (quotient * q1);
            if (q2 > maxDenominator)
            {
                break;
            }

            (p0, q0, p1, q1) = (p1, q1, p0 + ((long)quotient * p1), (long)q2);
            (n, d) = (d, remainder);
        }

        if (d == 0)
        {
            return (p1, q1);
        }

        long steps = (maxDenominator - q0) / q1;
        long boundNumerator = p0 + (steps * p1);
        long boundDenominator = q0 + (steps * q1);

        decimal boundError = Math.Abs((boundNumerator / (decimal)boundDenominator) - fraction);
        decimal convergentError = Math.Abs((p1 / (decimal)q1) - fraction);

        // On a tie the convergent wins: it has the smaller denominator.
        return convergentError <= boundError ? (p1, q1) : (boundNumerator, boundDenominator);
    }

    private static string RenderFraction(bool negative, string wholeText, long numerator, long denominator)
    {
        bool hasWhole = wholeText != ZeroText;
        if (!hasWhole && numerator == 0)
        {
            return ZeroText;
        }

        string sign = negative ? "-" : string.Empty;
        if (numerator == 0)
        {
            return $"{sign}{wholeText}";
        }

        string fractionText =
            $"{numerator.ToString(CultureInfo.InvariantCulture)}/{denominator.ToString(CultureInfo.InvariantCulture)}";

        return hasWhole ? $"{sign}{wholeText} {fractionText}" : $"{sign}{fractionText}";
    }
}
