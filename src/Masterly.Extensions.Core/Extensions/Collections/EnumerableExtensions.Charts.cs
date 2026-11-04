using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <remarks>
/// The charts are plain text for consoles and logs. Width is measured in UTF-16 characters, so East Asian wide
/// characters and emoji in labels can misalign the columns. Numbers are formatted with the invariant culture.
/// </remarks>
public static partial class EnumerableExtensions
{
    /// <summary>
    /// Draws the values as a one-line sparkline of block characters (<c>▁▂▃▄▅▆▇█</c>), scaled between the
    /// smallest and the largest value. Equal values draw the middle block; <see cref="double.NaN"/> draws a space.
    /// </summary>
    /// <example>
    /// <code>
    /// new[] { 1, 5, 3, 8, 2 }.ToSparkline()   // "▁▅▃█▂"
    /// </code>
    /// </example>
    /// <param name="source">The values.</param>
    /// <returns>One character per value, or an empty string for an empty sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static string ToSparkline(this IEnumerable<double> source)
    {
        Check.NotNull(source);

        return TextCharts.Sparkline(source);
    }

    /// <inheritdoc cref="ToSparkline(IEnumerable{double})"/>
    public static string ToSparkline(this IEnumerable<int> source)
    {
        return ToDoubles(source).ToSparkline();
    }

    /// <inheritdoc cref="ToSparkline(IEnumerable{double})"/>
    public static string ToSparkline(this IEnumerable<long> source)
    {
        return ToDoubles(source).ToSparkline();
    }

    /// <inheritdoc cref="ToSparkline(IEnumerable{double})"/>
    public static string ToSparkline(this IEnumerable<decimal> source)
    {
        Check.NotNull(source);

        return source.Select(value => (double)value).ToSparkline();
    }

    /// <summary>
    /// Draws a horizontal bar chart, one line per item: the label, a bar scaled to the largest value
    /// (40 characters wide, with eighth-cell precision) and the value. Negative values draw no bar.
    /// </summary>
    /// <example>
    /// <code>
    /// requests.ToBarChart(r => r.Method, r => r.Count, width: 20)
    /// // GET   ████████████████████  1,240
    /// // POST  ██████▋               410
    /// </code>
    /// </example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="label">Returns an item's label (line breaks become spaces).</param>
    /// <param name="value">Returns an item's value.</param>
    /// <returns>The chart text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static string ToBarChart<T>(this IEnumerable<T> source, Func<T, string?> label, Func<T, double> value)
    {
        return source.ToBarChart(label, value, TextCharts.DefaultWidth);
    }

    /// <summary>
    /// Draws a horizontal bar chart, one line per item: the label, a bar scaled to the largest value
    /// (<paramref name="width"/> characters wide, with eighth-cell precision) and the value.
    /// Negative values draw no bar.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="label">Returns an item's label (line breaks become spaces).</param>
    /// <param name="value">Returns an item's value.</param>
    /// <param name="width">The width of the longest bar, in characters.</param>
    /// <returns>The chart text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is not positive.</exception>
    public static string ToBarChart<T>(
        this IEnumerable<T> source,
        Func<T, string?> label,
        Func<T, double> value,
        int width)
    {
        Check.NotNull(source);
        Check.NotNull(label);
        Check.NotNull(value);
        Check.Positive(width);

        return TextCharts.BarChart(source.Select(item => (label(item), value(item))).ToList(), width);
    }

    /// <summary>
    /// Draws a horizontal bar chart from (label, value) pairs: the label, a bar scaled to the largest value
    /// (40 characters wide, with eighth-cell precision) and the value. Negative values draw no bar.
    /// </summary>
    /// <example>
    /// <code>
    /// new[] { ("GET", 1240.0), ("POST", 410.0) }.ToBarChart(20)
    /// // GET   ████████████████████  1,240
    /// // POST  ██████▋               410
    /// </code>
    /// </example>
    /// <param name="source">The labelled values (line breaks in labels become spaces).</param>
    /// <returns>The chart text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static string ToBarChart(this IEnumerable<(string Label, double Value)> source)
    {
        return source.ToBarChart(TextCharts.DefaultWidth);
    }

    /// <summary>
    /// Draws a horizontal bar chart from (label, value) pairs: the label, a bar scaled to the largest value
    /// (<paramref name="width"/> characters wide, with eighth-cell precision) and the value.
    /// Negative values draw no bar.
    /// </summary>
    /// <param name="source">The labelled values (line breaks in labels become spaces).</param>
    /// <param name="width">The width of the longest bar, in characters.</param>
    /// <returns>The chart text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is not positive.</exception>
    public static string ToBarChart(this IEnumerable<(string Label, double Value)> source, int width)
    {
        Check.NotNull(source);
        Check.Positive(width);

        return TextCharts.BarChart(source.Select(item => ((string?)item.Label, item.Value)).ToList(), width);
    }

    /// <summary>
    /// Draws a histogram: the values are split into <paramref name="buckets"/> equal-width ranges between the
    /// smallest and the largest value (the largest value falls into the last range), one line per range with its
    /// bounds, a bar scaled to the fullest range (40 characters wide) and the count. <see cref="double.NaN"/> values
    /// are skipped; a single distinct value gives one range holding everything.
    /// </summary>
    /// <example>
    /// <code>
    /// new[] { 1, 2, 2, 3, 8, 9 }.ToHistogram(buckets: 2, width: 10)
    /// // 1 – 5  ██████████  4
    /// // 5 – 9  █████       2
    /// </code>
    /// </example>
    /// <param name="source">The values.</param>
    /// <param name="buckets">The number of ranges.</param>
    /// <returns>The histogram text, using <see cref="Environment.NewLine"/> between lines;
    /// empty for no values.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="buckets"/> is not positive.</exception>
    public static string ToHistogram(this IEnumerable<double> source, int buckets)
    {
        return source.ToHistogram(buckets, TextCharts.DefaultWidth);
    }

    /// <summary>
    /// Draws a histogram: the values are split into <paramref name="buckets"/> equal-width ranges between the
    /// smallest and the largest value (the largest value falls into the last range), one line per range with its
    /// bounds, a bar scaled to the fullest range (<paramref name="width"/> characters wide) and the count.
    /// <see cref="double.NaN"/> values are skipped; a single distinct value gives one range holding everything.
    /// </summary>
    /// <param name="source">The values.</param>
    /// <param name="buckets">The number of ranges.</param>
    /// <param name="width">The width of the longest bar, in characters.</param>
    /// <returns>The histogram text, using <see cref="Environment.NewLine"/> between lines;
    /// empty for no values.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="buckets"/> or <paramref name="width"/> is not positive.
    /// </exception>
    public static string ToHistogram(this IEnumerable<double> source, int buckets, int width)
    {
        Check.NotNull(source);
        Check.Positive(buckets);
        Check.Positive(width);

        return TextCharts.Histogram(source, buckets, width);
    }

    /// <inheritdoc cref="ToHistogram(IEnumerable{double}, int)"/>
    public static string ToHistogram(this IEnumerable<int> source, int buckets)
    {
        return ToDoubles(source).ToHistogram(buckets);
    }

    /// <inheritdoc cref="ToHistogram(IEnumerable{double}, int, int)"/>
    public static string ToHistogram(this IEnumerable<int> source, int buckets, int width)
    {
        return ToDoubles(source).ToHistogram(buckets, width);
    }

    /// <inheritdoc cref="ToHistogram(IEnumerable{double}, int)"/>
    public static string ToHistogram(this IEnumerable<long> source, int buckets)
    {
        return ToDoubles(source).ToHistogram(buckets);
    }

    /// <inheritdoc cref="ToHistogram(IEnumerable{double}, int, int)"/>
    public static string ToHistogram(this IEnumerable<long> source, int buckets, int width)
    {
        return ToDoubles(source).ToHistogram(buckets, width);
    }

    /// <summary>
    /// Draws a timeline (a text Gantt chart): one line per item with its label, a 40-character track where the
    /// item's interval is filled (<c>█</c>) and the rest dotted (<c>·</c>), and the start and end as offsets from
    /// the earliest start (<c>0ms</c>, <c>250ms</c>, <c>1.2s</c>, <c>3m 05s</c>, <c>1h 02m</c>). The track spans
    /// from the earliest start to the latest end; every interval fills at least one cell.
    /// </summary>
    /// <example>
    /// <code>
    /// steps.ToTimeline(s => s.Name, s => s.StartedAt, s => s.FinishedAt, width: 20)
    /// // restore  ████················  0ms → 1.2s
    /// // build    ····█████████·······  1.2s → 3.9s
    /// // test     ·············███████  3.9s → 6.0s
    /// </code>
    /// </example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="label">Returns an item's label (line breaks become spaces).</param>
    /// <param name="start">Returns when an item starts.</param>
    /// <param name="end">Returns when an item ends.</param>
    /// <returns>The timeline text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">An item ends before it starts; the message names its index.</exception>
    public static string ToTimeline<T>(
        this IEnumerable<T> source,
        Func<T, string?> label,
        Func<T, DateTime> start,
        Func<T, DateTime> end)
    {
        return source.ToTimeline(label, start, end, TextCharts.DefaultWidth);
    }

    /// <summary>
    /// Draws a timeline (a text Gantt chart): one line per item with its label, a <paramref name="width"/>-character
    /// track where the item's interval is filled (<c>█</c>) and the rest dotted (<c>·</c>), and the start and end as
    /// offsets from the earliest start (<c>0ms</c>, <c>250ms</c>, <c>1.2s</c>, <c>3m 05s</c>, <c>1h 02m</c>).
    /// The track spans from the earliest start to the latest end; every interval fills at least one cell.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="label">Returns an item's label (line breaks become spaces).</param>
    /// <param name="start">Returns when an item starts.</param>
    /// <param name="end">Returns when an item ends.</param>
    /// <param name="width">The width of the track, in characters.</param>
    /// <returns>The timeline text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is not positive.</exception>
    /// <exception cref="ArgumentException">An item ends before it starts; the message names its index.</exception>
    public static string ToTimeline<T>(
        this IEnumerable<T> source,
        Func<T, string?> label,
        Func<T, DateTime> start,
        Func<T, DateTime> end,
        int width)
    {
        Check.NotNull(source);
        Check.NotNull(label);
        Check.NotNull(start);
        Check.NotNull(end);
        Check.Positive(width);

        return TextCharts.Timeline(
            TimelineItems(source, item => (label(item), start(item).Ticks, end(item).Ticks)),
            width);
    }

    /// <summary>
    /// Draws a timeline (a text Gantt chart) from offsets measured from a common zero, such as
    /// <see cref="Diagnostics.Stopwatch"/> readings: one line per item with its label, a 40-character track where
    /// the item's interval is filled (<c>█</c>) and the rest dotted (<c>·</c>), and the start and end as offsets from
    /// the earliest start (<c>0ms</c>, <c>250ms</c>, <c>1.2s</c>, <c>3m 05s</c>, <c>1h 02m</c>). The track spans
    /// from the earliest start to the latest end; every interval fills at least one cell.
    /// </summary>
    /// <example>
    /// <code>
    /// steps.ToTimeline(s => s.Name, s => s.Started, s => s.Finished, width: 20)
    /// // restore  ████················  0ms → 1.2s
    /// // build    ····█████████·······  1.2s → 3.9s
    /// // test     ·············███████  3.9s → 6.0s
    /// </code>
    /// </example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="label">Returns an item's label (line breaks become spaces).</param>
    /// <param name="start">Returns the offset at which an item starts.</param>
    /// <param name="end">Returns the offset at which an item ends.</param>
    /// <returns>The timeline text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">An item ends before it starts; the message names its index.</exception>
    public static string ToTimeline<T>(
        this IEnumerable<T> source,
        Func<T, string?> label,
        Func<T, TimeSpan> start,
        Func<T, TimeSpan> end)
    {
        return source.ToTimeline(label, start, end, TextCharts.DefaultWidth);
    }

    /// <summary>
    /// Draws a timeline (a text Gantt chart) from offsets measured from a common zero, such as
    /// <see cref="Diagnostics.Stopwatch"/> readings: one line per item with its label, a
    /// <paramref name="width"/>-character track where the item's interval is filled (<c>█</c>) and the rest dotted
    /// (<c>·</c>), and the start and end as offsets from the earliest start (<c>0ms</c>, <c>250ms</c>, <c>1.2s</c>,
    /// <c>3m 05s</c>, <c>1h 02m</c>).
    /// The track spans from the earliest start to the latest end; every interval fills at least one cell.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="label">Returns an item's label (line breaks become spaces).</param>
    /// <param name="start">Returns the offset at which an item starts.</param>
    /// <param name="end">Returns the offset at which an item ends.</param>
    /// <param name="width">The width of the track, in characters.</param>
    /// <returns>The timeline text, using <see cref="Environment.NewLine"/> between lines; empty for no items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is not positive.</exception>
    /// <exception cref="ArgumentException">An item ends before it starts; the message names its index.</exception>
    public static string ToTimeline<T>(
        this IEnumerable<T> source,
        Func<T, string?> label,
        Func<T, TimeSpan> start,
        Func<T, TimeSpan> end,
        int width)
    {
        Check.NotNull(source);
        Check.NotNull(label);
        Check.NotNull(start);
        Check.NotNull(end);
        Check.Positive(width);

        return TextCharts.Timeline(
            TimelineItems(source, item => (label(item), start(item).Ticks, end(item).Ticks)),
            width);
    }

    /// <summary>
    /// Lays the strings out in columns like the <c>ls</c> command: filled top to bottom, then left to right, with as
    /// many columns as fit in <paramref name="totalWidth"/> (two spaces between columns, each column as wide as its
    /// widest item). A string wider than <paramref name="totalWidth"/> forces one item per line.
    /// </summary>
    /// <example>
    /// <code>
    /// new[] { "alpha", "beta", "gamma", "delta", "epsilon" }.ToColumns(20)
    /// // alpha  delta
    /// // beta   epsilon
    /// // gamma
    /// </code>
    /// </example>
    /// <param name="source">The strings (<c>null</c> becomes empty; line breaks become spaces).</param>
    /// <param name="totalWidth">The width available, in characters.</param>
    /// <returns>The rows, using <see cref="Environment.NewLine"/> between lines and no trailing spaces;
    /// empty for no items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="totalWidth"/> is not positive.</exception>
    public static string ToColumns(this IEnumerable<string?> source, int totalWidth)
    {
        Check.NotNull(source);
        Check.Positive(totalWidth);

        return TextCharts.Columns(source.Select(item => item ?? string.Empty).ToList(), totalWidth);
    }

    private static List<(string? Label, long StartTicks, long EndTicks)> TimelineItems<T>(
        IEnumerable<T> source,
        Func<T, (string? Label, long StartTicks, long EndTicks)> selector)
    {
        List<(string? Label, long StartTicks, long EndTicks)> items = source.Select(selector).ToList();
        for (int index = 0; index < items.Count; index++)
        {
            if (items[index].EndTicks < items[index].StartTicks)
            {
                throw new ArgumentException($"The item at index {index} ends before it starts.", nameof(source));
            }
        }

        return items;
    }
}
