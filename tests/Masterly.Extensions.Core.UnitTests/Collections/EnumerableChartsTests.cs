using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableChartsTests
{
    private static readonly DateTime Origin = new DateTime(2024, 5, 17, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ToSparkline_WhenValuesVary_ShouldScaleBetweenMinAndMax()
    {
        // Act
        string sparkline = new[] { 1, 5, 3, 8, 2 }.ToSparkline();

        // Assert
        sparkline.Should().Be("▁▅▃█▂");
    }

    [Fact]
    public void ToSparkline_WhenValuesAreDoubles_ShouldRoundMidpointsUp()
    {
        // Act
        string sparkline = new[] { 0.0, 0.5, 1.0 }.ToSparkline();

        // Assert
        sparkline.Should().Be("▁▅█");
    }

    [Fact]
    public void ToSparkline_WhenAllValuesAreEqual_ShouldDrawMiddleBlocks()
    {
        // Act
        string sparkline = new[] { 4, 4, 4 }.ToSparkline();

        // Assert
        sparkline.Should().Be("▄▄▄");
    }

    [Fact]
    public void ToSparkline_WhenSourceIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string sparkline = Array.Empty<double>().ToSparkline();

        // Assert
        sparkline.Should().BeEmpty();
    }

    [Fact]
    public void ToSparkline_WhenAValueIsNaN_ShouldDrawASpaceAndIgnoreItForScaling()
    {
        // Act
        string sparkline = new[] { 1.0, double.NaN, 3.0 }.ToSparkline();

        // Assert
        sparkline.Should().Be("▁ █");
    }

    [Fact]
    public void ToSparkline_WhenEveryValueIsNaN_ShouldDrawOnlySpaces()
    {
        // Act
        string sparkline = new[] { double.NaN, double.NaN }.ToSparkline();

        // Assert
        sparkline.Should().Be("  ");
    }

    [Fact]
    public void ToSparkline_WhenValuesAreLongsOrDecimals_ShouldScaleLikeDoubles()
    {
        // Act
        string longs = new[] { 1L, 8L }.ToSparkline();
        string decimals = new[] { 1m, 4.5m, 8m }.ToSparkline();

        // Assert
        longs.Should().Be("▁█");
        decimals.Should().Be("▁▅█");
    }

    [Fact]
    public void ToSparkline_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<double> doubles = null!;
        IEnumerable<int> ints = null!;

        // Act
        Action doublesAct = () => doubles.ToSparkline();
        Action intsAct = () => ints.ToSparkline();

        // Assert
        doublesAct.Should().Throw<ArgumentNullException>().WithParameterName("source");
        intsAct.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToBarChart_WhenGivenPairs_ShouldScaleBarsToTheLargestValue()
    {
        // Arrange
        (string, double)[] requests = { ("GET", 1240), ("POST", 410) };

        // Act
        string chart = requests.ToBarChart(20);

        // Assert
        chart.Should().Be(Lines(
            "GET   ████████████████████  1,240",
            "POST  ██████▋               410"));
    }

    [Fact]
    public void ToBarChart_WhenGivenSelectors_ShouldRenderLikeThePairOverload()
    {
        // Arrange
        Hit[] hits = { new Hit("GET", 1240), new Hit("POST", 410) };

        // Act
        string chart = hits.ToBarChart(hit => hit.Method, hit => hit.Count, 20);

        // Assert
        chart.Should().Be(Lines(
            "GET   ████████████████████  1,240",
            "POST  ██████▋               410"));
    }

    [Fact]
    public void ToBarChart_WhenValueIsAFractionOfACell_ShouldDrawAPartialBlock()
    {
        // Arrange
        (string, double)[] items = { ("a", 5.5), ("b", 10) };

        // Act
        string chart = items.ToBarChart(10);

        // Assert
        chart.Should().Be(Lines(
            "a  █████▌      5.5",
            "b  ██████████  10"));
    }

    [Fact]
    public void ToBarChart_WhenWidthIsOmitted_ShouldUseFortyCharacters()
    {
        // Act
        string chart = new[] { new Hit("x", 1) }.ToBarChart(hit => hit.Method, hit => hit.Count);
        string pairChart = new[] { ("x", 1.0) }.ToBarChart();

        // Assert
        chart.Should().Be($"x  {new string('█', 40)}  1");
        pairChart.Should().Be(chart);
    }

    [Fact]
    public void ToBarChart_WhenAValueIsNegative_ShouldDrawNoBarForIt()
    {
        // Arrange
        (string, double)[] items = { ("neg", -5), ("pos", 5) };

        // Act
        string chart = items.ToBarChart(4);

        // Assert
        chart.Should().Be(Lines(
            "neg        -5",
            "pos  ████  5"));
    }

    [Fact]
    public void ToBarChart_WhenTheLargestValueIsZero_ShouldDrawNoBars()
    {
        // Arrange
        (string, double)[] items = { ("a", 0), ("b", 0) };

        // Act
        string chart = items.ToBarChart(4);

        // Assert
        chart.Should().Be(Lines(
            "a        0",
            "b        0"));
    }

    [Fact]
    public void ToBarChart_WhenValueHasManyDigits_ShouldGroupThousandsAndKeepTwoDecimals()
    {
        // Act
        string chart = new[] { ("total", 1234567.891) }.ToBarChart(1);

        // Assert
        chart.Should().Be("total  █  1,234,567.89");
    }

    [Fact]
    public void ToBarChart_WhenALabelContainsLineBreaks_ShouldReplaceThemWithSpaces()
    {
        // Act
        string chart = new[] { ("a\r\nb\nc", 1.0) }.ToBarChart(1);

        // Assert
        chart.Should().Be("a b c  █  1");
    }

    [Fact]
    public void ToBarChart_WhenSourceIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string chart = Array.Empty<(string, double)>().ToBarChart();

        // Assert
        chart.Should().BeEmpty();
    }

    [Fact]
    public void ToBarChart_WhenWidthIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action pairs = () => new[] { ("a", 1.0) }.ToBarChart(0);
        Action selectors = () => new[] { new Hit("a", 1) }.ToBarChart(hit => hit.Method, hit => hit.Count, 0);

        // Assert
        pairs.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("width");
        selectors.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("width");
    }

    [Fact]
    public void ToBarChart_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<(string Label, double Value)> pairs = null!;
        IEnumerable<Hit> hits = null!;

        // Act
        Action pairsAct = () => pairs.ToBarChart();
        Action hitsAct = () => hits.ToBarChart(hit => hit.Method, hit => hit.Count);

        // Assert
        pairsAct.Should().Throw<ArgumentNullException>().WithParameterName("source");
        hitsAct.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToBarChart_WhenASelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Hit[] hits = { new Hit("a", 1) };

        // Act
        Action labelAct = () => hits.ToBarChart(null!, hit => hit.Count);
        Action valueAct = () => hits.ToBarChart(hit => hit.Method, null!);

        // Assert
        labelAct.Should().Throw<ArgumentNullException>().WithParameterName("label");
        valueAct.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Fact]
    public void ToHistogram_WhenValuesSpreadOverTwoBuckets_ShouldCountEachBucketAndScaleToTheFullest()
    {
        // Act
        string histogram = new[] { 1, 2, 2, 3, 8, 9 }.ToHistogram(2, 10);

        // Assert
        histogram.Should().Be(Lines(
            "1 – 5  ██████████  4",
            "5 – 9  █████       2"));
    }

    [Fact]
    public void ToHistogram_WhenLabelsDiffer_ShouldRightAlignThemAndPutTheMaximumInTheLastBucket()
    {
        // Act
        string histogram = new[] { 0.0, 10.0 }.ToHistogram(2, 2);

        // Assert
        histogram.Should().Be(Lines(
            " 0 – 5  ██  1",
            "5 – 10  ██  1"));
    }

    [Fact]
    public void ToHistogram_WhenBoundsAreFractional_ShouldFormatThemWithTwoDecimals()
    {
        // Act
        string histogram = new[] { 0.0, 1.0 }.ToHistogram(3, 3);

        // Assert
        histogram.Should().Be(Lines(
            "   0 – 0.33  ███  1",
            "0.33 – 0.67       0",
            "   0.67 – 1  ███  1"));
    }

    [Fact]
    public void ToHistogram_WhenAValueSitsOnABucketBoundary_ShouldPutItInTheUpperBucket()
    {
        // Act
        string histogram = new[] { 0.0, 0.1, 0.2, 0.3 }.ToHistogram(3, 2);

        // Assert
        histogram.Should().Be(Lines(
            "  0 – 0.1  █   1",
            "0.1 – 0.2  █   1",
            "0.2 – 0.3  ██  2"));
    }

    [Fact]
    public void ToHistogram_WhenAllValuesAreEqual_ShouldDrawOneBucketHoldingEverything()
    {
        // Act
        string histogram = new[] { 5L, 5L, 5L }.ToHistogram(3, 4);

        // Assert
        histogram.Should().Be("5 – 5  ████  3");
    }

    [Fact]
    public void ToHistogram_WhenWidthIsOmitted_ShouldUseFortyCharacters()
    {
        // Act
        string histogram = new[] { 7 }.ToHistogram(1);

        // Assert
        histogram.Should().Be($"7 – 7  {new string('█', 40)}  1");
    }

    [Fact]
    public void ToHistogram_WhenAValueIsNaN_ShouldSkipIt()
    {
        // Act
        string histogram = new[] { 1.0, double.NaN, 1.0 }.ToHistogram(2, 4);

        // Assert
        histogram.Should().Be("1 – 1  ████  2");
    }

    [Fact]
    public void ToHistogram_WhenSourceIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string histogram = Array.Empty<int>().ToHistogram(3);

        // Assert
        histogram.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0, 10, "buckets")]
    [InlineData(2, 0, "width")]
    public void ToHistogram_WhenBucketsOrWidthIsNotPositive_ShouldThrowArgumentOutOfRangeException(
        int buckets,
        int width,
        string parameterName)
    {
        // Act
        Action act = () => new[] { 1.0 }.ToHistogram(buckets, width);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(parameterName);
    }

    [Fact]
    public void ToHistogram_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<double> doubles = null!;
        IEnumerable<long> longs = null!;

        // Act
        Action doublesAct = () => doubles.ToHistogram(2);
        Action longsAct = () => longs.ToHistogram(2, 10);

        // Assert
        doublesAct.Should().Throw<ArgumentNullException>().WithParameterName("source");
        longsAct.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToTimeline_WhenGivenOffsets_ShouldDrawTracksAndCompactOffsets()
    {
        // Arrange
        Step[] steps =
        {
            new Step("restore", TimeSpan.Zero, TimeSpan.FromSeconds(1.2)),
            new Step("build", TimeSpan.FromSeconds(1.2), TimeSpan.FromSeconds(3.9)),
            new Step("test", TimeSpan.FromSeconds(3.9), TimeSpan.FromSeconds(6)),
        };

        // Act
        string timeline = steps.ToTimeline(step => step.Name, step => step.Start, step => step.End, 20);

        // Assert
        timeline.Should().Be(Lines(
            "restore  ████················  0ms → 1.2s",
            "build    ····█████████·······  1.2s → 3.9s",
            "test     ·············███████  3.9s → 6.0s"));
    }

    [Fact]
    public void ToTimeline_WhenGivenDateTimes_ShouldShowOffsetsFromTheEarliestStart()
    {
        // Arrange
        Run[] runs =
        {
            new Run("build", Origin.AddSeconds(1.2), Origin.AddSeconds(3.9)),
            new Run("restore", Origin, Origin.AddSeconds(1.2)),
        };

        // Act
        string timeline = runs.ToTimeline(run => run.Name, run => run.Start, run => run.End, 13);

        // Assert
        timeline.Should().Be(Lines(
            "build    ····█████████  1.2s → 3.9s",
            "restore  ████·········  0ms → 1.2s"));
    }

    [Fact]
    public void ToTimeline_WhenOffsetsAreLong_ShouldFormatMinutesHoursAndDays()
    {
        // Arrange
        Step[] steps =
        {
            new Step("a", TimeSpan.Zero, TimeSpan.FromMilliseconds(250)),
            new Step("b", new TimeSpan(0, 3, 5), new TimeSpan(1, 2, 0)),
            new Step("c", new TimeSpan(1, 2, 0), new TimeSpan(2, 3, 0, 0)),
        };

        // Act
        string timeline = steps.ToTimeline(step => step.Name, step => step.Start, step => step.End, 4);

        // Assert
        timeline.Should().Be(Lines(
            "a  █···  0ms → 250ms",
            "b  █···  3m 05s → 1h 02m",
            "c  ████  1h 02m → 2d 03h"));
    }

    [Fact]
    public void ToTimeline_WhenAnIntervalIsEmpty_ShouldStillFillOneCell()
    {
        // Arrange
        Step[] steps =
        {
            new Step("a", TimeSpan.Zero, TimeSpan.Zero),
            new Step("b", TimeSpan.Zero, TimeSpan.FromSeconds(10)),
        };

        // Act
        string timeline = steps.ToTimeline(step => step.Name, step => step.Start, step => step.End, 10);

        // Assert
        timeline.Should().Be(Lines(
            "a  █·········  0ms → 0ms",
            "b  ██████████  0ms → 10.0s"));
    }

    [Fact]
    public void ToTimeline_WhenEveryItemIsAnInstant_ShouldFillTheFirstCell()
    {
        // Act
        string timeline = new[] { new Step("a", TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5)) }
            .ToTimeline(step => step.Name, step => step.Start, step => step.End, 4);

        // Assert
        timeline.Should().Be("a  █···  0ms → 0ms");
    }

    [Fact]
    public void ToTimeline_WhenWidthIsOmitted_ShouldUseFortyCharacters()
    {
        // Act
        string timeline = new[] { new Step("a", TimeSpan.Zero, TimeSpan.FromSeconds(1)) }
            .ToTimeline(step => step.Name, step => step.Start, step => step.End);
        string dateTimeline = new[] { new Run("a", Origin, Origin.AddSeconds(1)) }
            .ToTimeline(run => run.Name, run => run.Start, run => run.End);

        // Assert
        timeline.Should().Be($"a  {new string('█', 40)}  0ms → 1.0s");
        dateTimeline.Should().Be(timeline);
    }

    [Fact]
    public void ToTimeline_WhenALabelContainsLineBreaks_ShouldReplaceThemWithSpaces()
    {
        // Act
        string timeline = new[] { new Step("a\nb", TimeSpan.Zero, TimeSpan.FromSeconds(1)) }
            .ToTimeline(step => step.Name, step => step.Start, step => step.End, 2);

        // Assert
        timeline.Should().Be("a b  ██  0ms → 1.0s");
    }

    [Fact]
    public void ToTimeline_WhenSourceIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string timeline = Array.Empty<Step>().ToTimeline(step => step.Name, step => step.Start, step => step.End);

        // Assert
        timeline.Should().BeEmpty();
    }

    [Fact]
    public void ToTimeline_WhenAnItemEndsBeforeItStarts_ShouldThrowArgumentExceptionNamingItsIndex()
    {
        // Arrange
        Step[] steps =
        {
            new Step("ok", TimeSpan.Zero, TimeSpan.FromSeconds(1)),
            new Step("bad", TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1)),
        };

        // Act
        Action act = () => steps.ToTimeline(step => step.Name, step => step.Start, step => step.End);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source").WithMessage("*index 1*");
    }

    [Fact]
    public void ToTimeline_WhenWidthIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Run[] runs = { new Run("a", Origin, Origin) };

        // Act
        Action act = () => runs.ToTimeline(run => run.Name, run => run.Start, run => run.End, 0);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("width");
    }

    [Fact]
    public void ToTimeline_WhenAnArgumentIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Step> nullSteps = null!;
        Step[] steps = { new Step("a", TimeSpan.Zero, TimeSpan.Zero) };

        // Act
        Action sourceAct = () => nullSteps.ToTimeline(step => step.Name, step => step.Start, step => step.End);
        Action labelAct = () => steps.ToTimeline(null!, step => step.Start, step => step.End);
        Action startAct = () => steps.ToTimeline(step => step.Name, (Func<Step, TimeSpan>)null!, step => step.End);
        Action endAct = () => steps.ToTimeline(step => step.Name, step => step.Start, (Func<Step, TimeSpan>)null!);

        // Assert
        sourceAct.Should().Throw<ArgumentNullException>().WithParameterName("source");
        labelAct.Should().Throw<ArgumentNullException>().WithParameterName("label");
        startAct.Should().Throw<ArgumentNullException>().WithParameterName("start");
        endAct.Should().Throw<ArgumentNullException>().WithParameterName("end");
    }

    [Fact]
    public void ToColumns_WhenItemsDoNotFitOnOneRow_ShouldFillColumnsTopToBottom()
    {
        // Act
        string columns = new[] { "alpha", "beta", "gamma", "delta", "epsilon" }.ToColumns(20);

        // Assert
        columns.Should().Be(Lines(
            "alpha  delta",
            "beta   epsilon",
            "gamma"));
    }

    [Fact]
    public void ToColumns_WhenItemsFitOnOneRow_ShouldUseASingleRow()
    {
        // Act
        string columns = new[] { "a", "bb", "c" }.ToColumns(20);

        // Assert
        columns.Should().Be("a  bb  c");
    }

    [Fact]
    public void ToColumns_WhenColumnsFillTheWidthExactly_ShouldUseThemAll()
    {
        // Act
        string columns = new[] { "a", "b", "c", "d", "e", "f" }.ToColumns(7);

        // Assert
        columns.Should().Be(Lines(
            "a  c  e",
            "b  d  f"));
    }

    [Fact]
    public void ToColumns_WhenTheLastColumnIsShorter_ShouldNotPadTheLastCellOfARow()
    {
        // Act
        string columns = new[] { "a", "bbb", "c" }.ToColumns(6);

        // Assert
        columns.Should().Be(Lines(
            "a    c",
            "bbb"));
    }

    [Fact]
    public void ToColumns_WhenAnItemIsWiderThanTheTotalWidth_ShouldPutEveryItemOnItsOwnRow()
    {
        // Act
        string columns = new[] { "short", "averylongitem", "x" }.ToColumns(5);

        // Assert
        columns.Should().Be(Lines(
            "short",
            "averylongitem",
            "x"));
    }

    [Fact]
    public void ToColumns_WhenAnItemIsNullOrHasLineBreaks_ShouldWriteItAsASingleLine()
    {
        // Act
        string columns = new[] { null, "a\nb" }.ToColumns(20);

        // Assert
        columns.Should().Be("  a b");
    }

    [Fact]
    public void ToColumns_WhenSourceIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string columns = Array.Empty<string>().ToColumns(10);

        // Assert
        columns.Should().BeEmpty();
    }

    [Fact]
    public void ToColumns_WhenTotalWidthIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => new[] { "a" }.ToColumns(0);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("totalWidth");
    }

    [Fact]
    public void ToColumns_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<string> source = null!;

        // Act
        Action act = () => source.ToColumns(10);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToHistogram_WhenLongValuesAndWidthIsOmitted_ShouldUseFortyCharacters()
    {
        // Act
        string histogram = new[] { 1L, 9L }.ToHistogram(2);

        // Assert
        histogram.Should().Be(Lines(
            $"1 – 5  {new string('█', 40)}  1",
            $"5 – 9  {new string('█', 40)}  1"));
    }

    [Fact]
    public void ToHistogram_WhenDivisionPutsAValueBelowItsBound_ShouldMoveItUpToTheBucketThatStartsThere()
    {
        // Arrange: 7 * (1.0 / 9) divided by the bucket width (1.0 / 9) is 6.999..., yet it equals the 8th lower bound.
        double[] values = { 0.0, 7 * (1.0 / 9), 1.0 };

        // Act
        string histogram = values.ToHistogram(9, 1);

        // Assert
        BucketCounts(histogram).Should().Equal(1, 0, 0, 0, 0, 0, 0, 1, 1);
    }

    [Fact]
    public void ToHistogram_WhenDivisionPutsAValueAboveItsBound_ShouldMoveItDownBelowThatBound()
    {
        // Arrange: 0.9625 divided by the bucket width (1.1 / 8) is 7, yet it is below the computed 8th lower bound.
        double[] values = { 0.0, 0.9625, 1.1 };

        // Act
        string histogram = values.ToHistogram(8, 1);

        // Assert
        BucketCounts(histogram).Should().Equal(1, 0, 0, 0, 0, 0, 1, 1);
    }

    private static string Lines(params string[] lines)
    {
        return string.Join(Environment.NewLine, lines);
    }

    private sealed record Hit(string Method, double Count);

    private sealed record Step(string Name, TimeSpan Start, TimeSpan End);

    private sealed record Run(string Name, DateTime Start, DateTime End);

    private static int[] BucketCounts(string histogram)
    {
        return histogram
            .Split(Environment.NewLine)
            .Select(row => int.Parse(row.Substring(row.LastIndexOf(' ') + 1), CultureInfo.InvariantCulture))
            .ToArray();
    }
}
