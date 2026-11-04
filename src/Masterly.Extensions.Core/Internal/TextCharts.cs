using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Renders sparklines, bar charts, histograms, timelines and column layouts as text for consoles and logs.
/// Width is measured in UTF-16 characters, so wide (CJK) characters and emoji can misalign.
/// </summary>
internal static class TextCharts
{
    public const int DefaultWidth = 40;

    private const string SparkLevels = "▁▂▃▄▅▆▇█";
    private const string PartialBlocks = "▏▎▍▌▋▊▉";
    private const char FullBlock = '█';
    private const char TrackDot = '·';
    private const char SparkGap = ' ';
    private const string Gap = "  ";
    private const string RangeSeparator = " – ";
    private const string Arrow = " → ";
    private const string ValueFormat = "#,0.##";
    private const string BoundFormat = "0.##";
    private const int EighthsPerCell = 8;

    public static string Sparkline(IEnumerable<double> values)
    {
        double[] points = values.ToArray();
        double[] finite = points.Where(point => !double.IsNaN(point)).ToArray();
        if (finite.Length == 0)
        {
            return new string(SparkGap, points.Length);
        }

        double min = finite.Min();
        double max = finite.Max();
        StringBuilder text = new StringBuilder(points.Length);
        foreach (double point in points)
        {
            text.Append(double.IsNaN(point) ? SparkGap : SparkLevels[SparkLevel(point, min, max)]);
        }

        return text.ToString();
    }

    public static string BarChart(IReadOnlyList<(string? Label, double Value)> items, int width)
    {
        if (items.Count == 0)
        {
            return string.Empty;
        }

        string[] labels = items.Select(item => SingleLine(item.Label)).ToArray();
        int labelWidth = labels.Max(label => label.Length);
        double max = items.Max(item => item.Value);

        return JoinLines(items.Select((item, index) =>
            Row(labels[index].PadRight(labelWidth), Bar(Fraction(item.Value, max), width), Number(item.Value))));
    }

    public static string Histogram(IEnumerable<double> values, int buckets, int width)
    {
        double[] points = values.Where(point => !double.IsNaN(point)).ToArray();
        if (points.Length == 0)
        {
            return string.Empty;
        }

        double min = points.Min();
        double max = points.Max();
        int bucketCount = min == max ? 1 : buckets;
        double bucketWidth = (max - min) / bucketCount;
        int[] counts = new int[bucketCount];
        foreach (double point in points)
        {
            counts[BucketIndex(point, min, bucketWidth, bucketCount)]++;
        }

        string[] labels = Enumerable.Range(0, bucketCount)
            .Select(bucket => BucketLabel(min, max, bucketWidth, bucket, bucketCount))
            .ToArray();
        int labelWidth = labels.Max(label => label.Length);
        int largest = counts.Max();

        return JoinLines(counts.Select((count, bucket) =>
            Row(labels[bucket].PadLeft(labelWidth), Bar(Fraction(count, largest), width), Integer(count))));
    }

    public static string Timeline(IReadOnlyList<(string? Label, long StartTicks, long EndTicks)> items, int width)
    {
        if (items.Count == 0)
        {
            return string.Empty;
        }

        string[] labels = items.Select(item => SingleLine(item.Label)).ToArray();
        int labelWidth = labels.Max(label => label.Length);
        long origin = items.Min(item => item.StartTicks);
        long total = items.Max(item => item.EndTicks) - origin;

        return JoinLines(items.Select((item, index) =>
        {
            long start = item.StartTicks - origin;
            long end = item.EndTicks - origin;
            string offsets = $"{CompactDuration(start)}{Arrow}{CompactDuration(end)}";
            return Row(labels[index].PadRight(labelWidth), Track(start, end, total, width), offsets);
        }));
    }

    public static string Columns(IReadOnlyList<string> items, int totalWidth)
    {
        if (items.Count == 0)
        {
            return string.Empty;
        }

        string[] cells = items.Select(SingleLine).ToArray();
        int[] widths = FitColumns(cells, totalWidth, out int rows);
        StringBuilder text = new StringBuilder();
        for (int row = 0; row < rows; row++)
        {
            AppendColumnRow(text, cells, widths, rows, row);
        }

        return text.ToString();
    }

    /// <summary>Formats an offset compactly: 0ms, 250ms, 1.2s, 3m 05s, 1h 02m, 2d 03h.</summary>
    public static string CompactDuration(long ticks)
    {
        TimeSpan duration = TimeSpan.FromTicks(ticks);
        if (duration < TimeSpan.FromSeconds(1))
        {
            return $"{Integer((long)Math.Round(duration.TotalMilliseconds))}ms";
        }

        if (duration < TimeSpan.FromMinutes(1))
        {
            return $"{duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)}s";
        }

        if (duration < TimeSpan.FromHours(1))
        {
            return $"{Integer(duration.Minutes)}m {TwoDigits(duration.Seconds)}s";
        }

        if (duration < TimeSpan.FromDays(1))
        {
            return $"{Integer(duration.Hours)}h {TwoDigits(duration.Minutes)}m";
        }

        return $"{Integer(duration.Days)}d {TwoDigits(duration.Hours)}h";
    }

    /// <summary>Draws a bar of <paramref name="width"/> cells filled to the given fraction, in eighths.</summary>
    public static string Bar(double fraction, int width)
    {
        int eighths = (int)Math.Round(fraction * width * EighthsPerCell, MidpointRounding.AwayFromZero);
        int full = eighths / EighthsPerCell;
        int remainder = eighths % EighthsPerCell;
        string partial = remainder == 0 ? string.Empty : PartialBlocks[remainder - 1].ToString();

        return (new string(FullBlock, full) + partial).PadRight(width);
    }

    private static int SparkLevel(double value, double min, double max)
    {
        int topLevel = SparkLevels.Length - 1;
        double ratio = (value - min) / (max - min);
        if (max == min || double.IsNaN(ratio))
        {
            return topLevel / 2;
        }

        int level = (int)Math.Round(ratio * topLevel, MidpointRounding.AwayFromZero);
        return Math.Max(0, Math.Min(topLevel, level));
    }

    private static double Fraction(double value, double max)
    {
        if (max <= 0 || !(value > 0))
        {
            return 0;
        }

        double fraction = value / max;
        return double.IsNaN(fraction) ? 0 : Math.Min(1, fraction);
    }

    private static int BucketIndex(double value, double min, double bucketWidth, int bucketCount)
    {
        int index = bucketWidth == 0
            ? 0
            : (int)Math.Min(bucketCount - 1, Math.Floor((value - min) / bucketWidth));

        // Floating-point division can land a boundary value one bucket off; align with the printed bounds.
        while (index < bucketCount - 1 && value >= min + ((index + 1) * bucketWidth))
        {
            index++;
        }

        while (index > 0 && value < min + (index * bucketWidth))
        {
            index--;
        }

        return index;
    }

    private static string BucketLabel(double min, double max, double bucketWidth, int bucket, int bucketCount)
    {
        double lower = min + (bucket * bucketWidth);
        double upper = bucket == bucketCount - 1 ? max : min + ((bucket + 1) * bucketWidth);

        return $"{Bound(lower)}{RangeSeparator}{Bound(upper)}";
    }

    private static string Bound(double value)
    {
        return value.ToString(BoundFormat, CultureInfo.InvariantCulture);
    }

    private static string Track(long start, long end, long total, int width)
    {
        int startCell = total == 0 ? 0 : Cell(start, total, width);
        int endCell = total == 0 ? 1 : Cell(end, total, width);
        startCell = Math.Min(startCell, width - 1);
        endCell = Math.Max(startCell + 1, Math.Min(endCell, width));

        return new string(TrackDot, startCell)
            + new string(FullBlock, endCell - startCell)
            + new string(TrackDot, width - endCell);
    }

    private static int Cell(long offset, long total, int width)
    {
        return (int)Math.Round((double)offset / total * width, MidpointRounding.AwayFromZero);
    }

    private static int[] FitColumns(string[] cells, int totalWidth, out int rows)
    {
        int maxColumns = Math.Max(1, Math.Min(cells.Length, (totalWidth + Gap.Length) / (1 + Gap.Length)));
        for (int columns = maxColumns; columns > 1; columns--)
        {
            rows = (cells.Length + columns - 1) / columns;
            int[] widths = ColumnWidths(cells, rows);
            if (widths.Sum() + (Gap.Length * (widths.Length - 1)) <= totalWidth)
            {
                return widths;
            }
        }

        rows = cells.Length;
        return ColumnWidths(cells, rows);
    }

    private static int[] ColumnWidths(string[] cells, int rows)
    {
        int columns = (cells.Length + rows - 1) / rows;
        return Enumerable.Range(0, columns)
            .Select(column => cells.Skip(column * rows).Take(rows).Max(cell => cell.Length))
            .ToArray();
    }

    private static void AppendColumnRow(StringBuilder text, string[] cells, int[] widths, int rows, int row)
    {
        if (row > 0)
        {
            text.Append(Environment.NewLine);
        }

        for (int column = 0; column < widths.Length; column++)
        {
            int index = (column * rows) + row;
            if (index >= cells.Length)
            {
                break;
            }

            bool isLastInRow = column == widths.Length - 1 || index + rows >= cells.Length;
            text.Append(isLastInRow ? cells[index] : cells[index].PadRight(widths[column]) + Gap);
        }
    }

    private static string Row(string label, string bar, string value)
    {
        return $"{label}{Gap}{bar}{Gap}{value}";
    }

    private static string Number(double value)
    {
        return value.ToString(ValueFormat, CultureInfo.InvariantCulture);
    }

    private static string Integer(long value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string TwoDigits(int value)
    {
        return value.ToString("00", CultureInfo.InvariantCulture);
    }

    private static string SingleLine(string? text)
    {
        return (text ?? string.Empty).Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
    }

    private static string JoinLines(IEnumerable<string> lines)
    {
        return string.Join(Environment.NewLine, lines);
    }
}
