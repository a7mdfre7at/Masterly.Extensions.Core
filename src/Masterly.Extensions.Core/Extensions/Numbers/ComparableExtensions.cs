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
}
