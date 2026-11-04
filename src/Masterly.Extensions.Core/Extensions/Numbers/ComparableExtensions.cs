using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for <see cref="IComparable{T}"/>.
/// </summary>
public static class ComparableExtensions
{
    /// <summary>
    /// Checks whether the value is between <paramref name="minInclusiveValue"/> and <paramref name="maxInclusiveValue"/>.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="minInclusiveValue">The lower bound (inclusive).</param>
    /// <param name="maxInclusiveValue">The upper bound (inclusive).</param>
    /// <returns><c>true</c> if the value is within the bounds.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    public static bool IsBetween<T>(this T value, T minInclusiveValue, T maxInclusiveValue)
        where T : IComparable<T>
    {
        Check.NotNull(value);

        return value.CompareTo(minInclusiveValue) >= 0 && value.CompareTo(maxInclusiveValue) <= 0;
    }

    /// <summary>
    /// Checks whether two ranges share any part. Ranges are half-open — the end is not included — so a booking
    /// that ends at 14:00 does not overlap one that starts at 14:00, and an empty range (start = end) overlaps
    /// nothing. Works on tuples of any comparable type.
    /// </summary>
    /// <example><c>(booking.Start, booking.End).Overlaps((other.Start, other.End))</c></example>
    /// <typeparam name="T">The value type (dates, numbers, times, ...).</typeparam>
    /// <param name="range">The first range as (Start, End).</param>
    /// <param name="other">The second range as (Start, End).</param>
    /// <returns><c>true</c> if the ranges overlap.</returns>
    /// <exception cref="ArgumentException">A range ends before it starts.</exception>
    public static bool Overlaps<T>(this (T Start, T End) range, (T Start, T End) other)
        where T : IComparable<T>
    {
        ValidateRange(range, nameof(range));
        ValidateRange(other, nameof(other));

        bool eitherIsEmpty = range.Start.CompareTo(range.End) == 0 || other.Start.CompareTo(other.End) == 0;

        return !eitherIsEmpty && range.Start.CompareTo(other.End) < 0 && other.Start.CompareTo(range.End) < 0;
    }

    /// <summary>
    /// Checks whether the value falls in the half-open range [Start, End): the start is included, the end is not.
    /// </summary>
    /// <example><c>(9, 17).Includes(hour)</c> — open from 9:00 until (not including) 17:00.</example>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="range">The range as (Start, End).</param>
    /// <param name="value">The value to check.</param>
    /// <returns><c>true</c> if Start ≤ value &lt; End.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The range ends before it starts.</exception>
    public static bool Includes<T>(this (T Start, T End) range, T value)
        where T : IComparable<T>
    {
        ValidateRange(range, nameof(range));
        Check.NotNull(value);

        return value.CompareTo(range.Start) >= 0 && value.CompareTo(range.End) < 0;
    }

    /// <summary>
    /// Limits the value to the range [<paramref name="min"/>, <paramref name="max"/>].
    /// Works for any comparable type: numbers, dates, strings, versions, ...
    /// </summary>
    /// <example><c>150.Clamp(0, 100)</c> returns <c>100</c>.</example>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound.</param>
    /// <returns><paramref name="min"/> if below it, <paramref name="max"/> if above it, otherwise the value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="min"/> is greater than <paramref name="max"/>.</exception>
    public static T Clamp<T>(this T value, T min, T max)
        where T : IComparable<T>
    {
        Check.NotNull(value);
        Check.NotNull(min);
        if (min.CompareTo(max) > 0)
        {
            throw new ArgumentException($"min ({min}) cannot be greater than max ({max}).", nameof(min));
        }

        if (value.CompareTo(min) < 0)
        {
            return min;
        }

        return value.CompareTo(max) > 0 ? max : value;
    }

    private static void ValidateRange<T>((T Start, T End) range, string parameterName)
        where T : IComparable<T>
    {
        if (range.Start is null || range.End is null || range.Start.CompareTo(range.End) > 0)
        {
            throw new ArgumentException(
                $"The range ({range.Start}, {range.End}) must have a start no later than its end.",
                parameterName);
        }
    }
}
