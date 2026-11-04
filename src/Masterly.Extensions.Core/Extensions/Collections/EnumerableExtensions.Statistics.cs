using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <remarks>
/// Statistics have overloads for <see cref="double"/>, <see cref="int"/>, <see cref="long"/> and <see cref="decimal"/>
/// because C# does not convert <c>IEnumerable&lt;int&gt;</c> to <c>IEnumerable&lt;double&gt;</c>.
/// For a property, project first: <c>orders.Select(o => o.Total).Median()</c>.
/// </remarks>
public static partial class EnumerableExtenstions
{
    private const double MaxPercentile = 100.0;

    /// <summary>
    /// Gets the middle value; for an even count, the average of the two middle values.
    /// </summary>
    /// <param name="source">The values.</param>
    /// <returns>The median.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> is empty.</exception>
    public static double Median(this IEnumerable<double> source)
    {
        return source.Percentile(MaxPercentile / 2);
    }

    /// <inheritdoc cref="Median(IEnumerable{double})"/>
    public static double Median(this IEnumerable<int> source)
    {
        return ToDoubles(source).Median();
    }

    /// <inheritdoc cref="Median(IEnumerable{double})"/>
    public static double Median(this IEnumerable<long> source)
    {
        return ToDoubles(source).Median();
    }

    /// <inheritdoc cref="Median(IEnumerable{double})"/>
    public static decimal Median(this IEnumerable<decimal> source)
    {
        return source.Percentile(MaxPercentile / 2);
    }

    /// <summary>
    /// Gets the value below which <paramref name="percentile"/> percent of the values fall, interpolating between
    /// neighbours (the same method as Excel's PERCENTILE.INC). <c>latencies.Percentile(95)</c> is the p95 latency.
    /// </summary>
    /// <param name="source">The values.</param>
    /// <param name="percentile">The percentile, from 0 to 100.</param>
    /// <returns>The percentile value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="percentile"/> is outside 0–100.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> is empty.</exception>
    public static double Percentile(this IEnumerable<double> source, double percentile)
    {
        double[] sorted = SortForPercentile(source, percentile);
        (int lower, int upper, double fraction) = PercentilePosition(sorted.Length, percentile);

        return sorted[lower] + ((sorted[upper] - sorted[lower]) * fraction);
    }

    /// <inheritdoc cref="Percentile(IEnumerable{double}, double)"/>
    public static double Percentile(this IEnumerable<int> source, double percentile)
    {
        return ToDoubles(source).Percentile(percentile);
    }

    /// <inheritdoc cref="Percentile(IEnumerable{double}, double)"/>
    public static double Percentile(this IEnumerable<long> source, double percentile)
    {
        return ToDoubles(source).Percentile(percentile);
    }

    /// <inheritdoc cref="Percentile(IEnumerable{double}, double)"/>
    public static decimal Percentile(this IEnumerable<decimal> source, double percentile)
    {
        decimal[] sorted = SortForPercentile(source, percentile);
        (int lower, int upper, double fraction) = PercentilePosition(sorted.Length, percentile);

        return sorted[lower] + ((sorted[upper] - sorted[lower]) * (decimal)fraction);
    }

    /// <summary>
    /// Gets the population standard deviation: how far values typically are from their average.
    /// (Divides by n. For a sample estimate, multiply by √(n / (n − 1)).)
    /// </summary>
    /// <param name="source">The values.</param>
    /// <returns>The standard deviation; 0 for a single value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> is empty.</exception>
    public static double StandardDeviation(this IEnumerable<double> source)
    {
        Check.NotNull(source);

        double[] values = source.ToArray();
        if (values.Length == 0)
        {
            throw new InvalidOperationException("Sequence contains no elements.");
        }

        double mean = values.Average();
        double variance = values.Sum(value => (value - mean) * (value - mean)) / values.Length;
        return Math.Sqrt(variance);
    }

    /// <inheritdoc cref="StandardDeviation(IEnumerable{double})"/>
    public static double StandardDeviation(this IEnumerable<int> source)
    {
        return ToDoubles(source).StandardDeviation();
    }

    /// <inheritdoc cref="StandardDeviation(IEnumerable{double})"/>
    public static double StandardDeviation(this IEnumerable<long> source)
    {
        return ToDoubles(source).StandardDeviation();
    }

    /// <inheritdoc cref="StandardDeviation(IEnumerable{double})"/>
    public static double StandardDeviation(this IEnumerable<decimal> source)
    {
        Check.NotNull(source);

        return source.Select(value => (double)value).StandardDeviation();
    }

    private static IEnumerable<double> ToDoubles(IEnumerable<int> source)
    {
        return Check.NotNull(source).Select(value => (double)value);
    }

    private static IEnumerable<double> ToDoubles(IEnumerable<long> source)
    {
        return Check.NotNull(source).Select(value => (double)value);
    }

    private static TValue[] SortForPercentile<TValue>(IEnumerable<TValue> source, double percentile)
    {
        Check.NotNull(source);
        if (double.IsNaN(percentile) || percentile < 0.0 || percentile > MaxPercentile)
        {
            throw new ArgumentOutOfRangeException(nameof(percentile), percentile, "Must be between 0 and 100.");
        }

        TValue[] sorted = source.OrderBy(value => value).ToArray();
        if (sorted.Length == 0)
        {
            throw new InvalidOperationException("Sequence contains no elements.");
        }

        return sorted;
    }

    private static (int Lower, int Upper, double Fraction) PercentilePosition(int count, double percentile)
    {
        double rank = percentile / MaxPercentile * (count - 1);
        int lower = (int)Math.Floor(rank);
        int upper = (int)Math.Ceiling(rank);

        return (lower, upper, rank - lower);
    }
}
