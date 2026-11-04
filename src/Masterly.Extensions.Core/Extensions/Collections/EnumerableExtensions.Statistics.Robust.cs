using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    private const double LowerQuartile = 25.0;
    private const double UpperQuartile = 75.0;
    private const double TukeyFenceFactor = 1.5;
    private const int MinimumCountForOutliers = 4;
    private const int MinimumCountForTrend = 2;

    /// <summary>
    /// Drops outliers using Tukey's fences: values below Q1 − 1.5·IQR or above Q3 + 1.5·IQR, with the quartiles
    /// computed like <see cref="Percentile(IEnumerable{double}, double)"/>. The rest keep their order.
    /// Fewer than four values are returned unchanged. The sequence is buffered, not streamed.
    /// </summary>
    /// <example><c>new[] { 10.0, 12, 11, 13, 12, 95 }.WithoutOutliers()</c> → <c>10, 12, 11, 13, 12</c>.</example>
    /// <param name="source">The values.</param>
    /// <returns>The values that are not outliers, in their original order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<double> WithoutOutliers(this IEnumerable<double> source)
    {
        Check.NotNull(source);

        return WithoutOutliersCore(source.ToArray(), value => value);
    }

    /// <inheritdoc cref="WithoutOutliers(IEnumerable{double})"/>
    public static IEnumerable<int> WithoutOutliers(this IEnumerable<int> source)
    {
        Check.NotNull(source);

        return WithoutOutliersCore(source.ToArray(), value => value);
    }

    /// <inheritdoc cref="WithoutOutliers(IEnumerable{double})"/>
    public static IEnumerable<long> WithoutOutliers(this IEnumerable<long> source)
    {
        Check.NotNull(source);

        return WithoutOutliersCore(source.ToArray(), value => value);
    }

    /// <summary>
    /// Gets the most frequent item. On a tie, the item that reached the winning count first wins.
    /// </summary>
    /// <example>
    /// <c>new[] { 3, 1, 3, 2, 1, 3 }.Mode()</c> → <c>3</c>; <c>"mississippi".Mode()</c> → <c>'s'</c>.
    /// </example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <returns>The mode.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> is empty.</exception>
    public static T Mode<T>(this IEnumerable<T> source)
        where T : notnull
    {
        Check.NotNull(source);

        Dictionary<T, int> counts = new Dictionary<T, int>();
        bool found = false;
        T mode = default!; // Assigned before use: `found` guards every read.
        int modeCount = 0;

        foreach (T item in source)
        {
            int count = counts.TryGetValue(item, out int previous) ? previous + 1 : 1;
            counts[item] = count;
            if (count > modeCount)
            {
                mode = item;
                modeCount = count;
                found = true;
            }
        }

        if (!found)
        {
            throw new InvalidOperationException("Sequence contains no elements.");
        }

        return mode;
    }

    /// <summary>
    /// Fits a least-squares line through the values plotted against their index (0, 1, 2, ...): the slope is the
    /// average change per step and the intercept the fitted value at index 0.
    /// </summary>
    /// <example><c>new[] { 2.0, 4, 6, 8 }.LinearTrend()</c> → <c>(Slope: 2, Intercept: 2)</c>.</example>
    /// <param name="source">The values, in order.</param>
    /// <returns>The slope and intercept of the fitted line.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> has fewer than two values.</exception>
    public static (double Slope, double Intercept) LinearTrend(this IEnumerable<double> source)
    {
        Check.NotNull(source);

        return source.Select((value, index) => ((double)index, value)).LinearTrend();
    }

    /// <summary>
    /// Fits a least-squares line <c>y = Slope · x + Intercept</c> through the points.
    /// </summary>
    /// <example>
    /// <c>new[] { (1.0, 3.0), (2.0, 5.0), (3.0, 7.0) }.LinearTrend()</c> → <c>(Slope: 2, Intercept: 1)</c>.
    /// </example>
    /// <param name="points">The (x, y) points.</param>
    /// <returns>The slope and intercept of the fitted line.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="points"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="points"/> has fewer than two points, or all points share the same x (the slope is undefined).
    /// </exception>
    public static (double Slope, double Intercept) LinearTrend(this IEnumerable<(double X, double Y)> points)
    {
        Check.NotNull(points);

        (double X, double Y)[] values = points.ToArray();
        if (values.Length < MinimumCountForTrend)
        {
            throw new InvalidOperationException("Sequence contains fewer than two elements.");
        }

        double meanX = values.Average(point => point.X);
        double meanY = values.Average(point => point.Y);
        double covariance = values.Sum(point => (point.X - meanX) * (point.Y - meanY));
        double varianceX = values.Sum(point => (point.X - meanX) * (point.X - meanX));
        if (varianceX == 0)
        {
            throw new InvalidOperationException("All points have the same X, so the slope is undefined.");
        }

        double slope = covariance / varianceX;
        return (slope, meanY - (slope * meanX));
    }

    private static IEnumerable<T> WithoutOutliersCore<T>(T[] values, Func<T, double> toDouble)
    {
        if (values.Length < MinimumCountForOutliers)
        {
            return values;
        }

        double[] doubles = values.Select(toDouble).ToArray();
        double lowerQuartile = doubles.Percentile(LowerQuartile);
        double upperQuartile = doubles.Percentile(UpperQuartile);
        double margin = (upperQuartile - lowerQuartile) * TukeyFenceFactor;
        double lowerFence = lowerQuartile - margin;
        double upperFence = upperQuartile + margin;

        return values.Where((value, index) => doubles[index] >= lowerFence && doubles[index] <= upperFence).ToArray();
    }
}
