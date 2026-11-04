using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableRobustStatisticsTests
{
    private const double Precision = 1e-9;

    [Fact]
    public void WithoutOutliers_WhenOneValueIsFarAbove_ShouldDropItAndKeepOrder()
    {
        // Act
        IEnumerable<double> result = new[] { 10.0, 12, 11, 13, 12, 95 }.WithoutOutliers();

        // Assert
        result.Should().Equal(10.0, 12, 11, 13, 12);
    }

    [Fact]
    public void WithoutOutliers_WhenOneValueIsFarBelow_ShouldDropIt()
    {
        // Act
        IEnumerable<double> result = new[] { -50.0, 10, 12, 11, 13, 12 }.WithoutOutliers();

        // Assert
        result.Should().Equal(10.0, 12, 11, 13, 12);
    }

    [Fact]
    public void WithoutOutliers_WhenValuesAreWithinTheFences_ShouldKeepThem()
    {
        // Arrange: Q1 = 10.5, Q3 = 12.5, fences 7.5 and 15.5.
        double[] values = { 9.0, 10, 12, 11, 13, 12, 15 };

        // Act
        IEnumerable<double> result = values.WithoutOutliers();

        // Assert
        result.Should().Equal(9.0, 10, 12, 11, 13, 12, 15);
    }

    [Fact]
    public void WithoutOutliers_WhenAllValuesAreEqual_ShouldKeepThem()
    {
        // Act
        IEnumerable<double> result = new[] { 5.0, 5, 5, 5, 5 }.WithoutOutliers();

        // Assert
        result.Should().Equal(5.0, 5, 5, 5, 5);
    }

    [Fact]
    public void WithoutOutliers_WhenFewerThanFourValues_ShouldReturnThemUnchanged()
    {
        // Act
        IEnumerable<double> result = new[] { 1.0, 1000, 2 }.WithoutOutliers();

        // Assert
        result.Should().Equal(1.0, 1000, 2);
    }

    [Fact]
    public void WithoutOutliers_WhenSequenceIsEmpty_ShouldReturnEmpty()
    {
        // Act
        IEnumerable<double> result = Array.Empty<double>().WithoutOutliers();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void WithoutOutliers_WhenValuesAreInts_ShouldReturnInts()
    {
        // Act
        IEnumerable<int> result = new[] { 10, 12, 11, 13, 12, 95 }.WithoutOutliers();

        // Assert
        result.Should().Equal(10, 12, 11, 13, 12);
    }

    [Fact]
    public void WithoutOutliers_WhenValuesAreLongs_ShouldReturnLongs()
    {
        // Act
        IEnumerable<long> result = new[] { 10L, 12, 11, 13, 12, -95 }.WithoutOutliers();

        // Assert
        result.Should().Equal(10L, 12, 11, 13, 12);
    }

    [Fact]
    public void WithoutOutliers_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<double> doubles = null!;
        IEnumerable<int> ints = null!;
        IEnumerable<long> longs = null!;

        // Act
        Action actDoubles = () => doubles.WithoutOutliers();
        Action actInts = () => ints.WithoutOutliers();
        Action actLongs = () => longs.WithoutOutliers();

        // Assert
        actDoubles.Should().Throw<ArgumentNullException>().WithParameterName("source");
        actInts.Should().Throw<ArgumentNullException>().WithParameterName("source");
        actLongs.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Mode_WhenOneValueIsMostFrequent_ShouldReturnIt()
    {
        // Act
        int result = new[] { 3, 1, 3, 2, 1, 3 }.Mode();

        // Assert
        result.Should().Be(3);
    }

    [Fact]
    public void Mode_WhenValuesAreChars_ShouldReturnTheMostFrequentChar()
    {
        // Act
        char result = "mississippi".Mode();

        // Assert
        result.Should().Be('s');
    }

    [Fact]
    public void Mode_WhenThereIsATie_ShouldReturnTheOneThatReachedTheCountFirst()
    {
        // Act
        string result = new[] { "b", "a", "a", "b" }.Mode();

        // Assert
        result.Should().Be("a");
    }

    [Fact]
    public void Mode_WhenAllValuesAreDistinct_ShouldReturnTheFirst()
    {
        // Act
        int result = new[] { 7, 8, 9 }.Mode();

        // Assert
        result.Should().Be(7);
    }

    [Fact]
    public void Mode_WhenSequenceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<int>().Mode();

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("Sequence contains no elements.");
    }

    [Fact]
    public void Mode_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Mode();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void LinearTrend_WhenValuesAreOnALine_ShouldReturnItsSlopeAndIntercept()
    {
        // Act
        (double slope, double intercept) = new[] { 2.0, 4, 6, 8 }.LinearTrend();

        // Assert
        slope.Should().BeApproximately(2.0, Precision);
        intercept.Should().BeApproximately(2.0, Precision);
    }

    [Fact]
    public void LinearTrend_WhenValuesAreNoisy_ShouldReturnTheLeastSquaresFit()
    {
        // Act
        (double slope, double intercept) = new[] { 1.0, 2, 3, 5 }.LinearTrend();

        // Assert
        slope.Should().BeApproximately(1.3, Precision);
        intercept.Should().BeApproximately(0.8, Precision);
    }

    [Fact]
    public void LinearTrend_WhenValuesDecrease_ShouldReturnANegativeSlope()
    {
        // Act
        (double slope, double intercept) = new[] { 10.0, 8, 6 }.LinearTrend();

        // Assert
        slope.Should().BeApproximately(-2.0, Precision);
        intercept.Should().BeApproximately(10.0, Precision);
    }

    [Fact]
    public void LinearTrend_WhenValuesAreConstant_ShouldReturnZeroSlope()
    {
        // Act
        (double slope, double intercept) = new[] { 5.0, 5, 5 }.LinearTrend();

        // Assert
        slope.Should().Be(0.0);
        intercept.Should().BeApproximately(5.0, Precision);
    }

    [Fact]
    public void LinearTrend_WhenFewerThanTwoValues_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => new[] { 1.0 }.LinearTrend();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void LinearTrend_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<double> source = null!;

        // Act
        Action act = () => source.LinearTrend();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void LinearTrend_WhenPointsAreGiven_ShouldFitAgainstTheirX()
    {
        // Act
        (double slope, double intercept) = new[] { (1.0, 3.0), (2.0, 5.0), (3.0, 7.0) }.LinearTrend();

        // Assert
        slope.Should().BeApproximately(2.0, Precision);
        intercept.Should().BeApproximately(1.0, Precision);
    }

    [Fact]
    public void LinearTrend_WhenPointsAreUnevenlySpaced_ShouldUseTheirX()
    {
        // Act
        (double slope, double intercept) = new[] { (0.0, 1.0), (10.0, 21.0), (100.0, 201.0) }.LinearTrend();

        // Assert
        slope.Should().BeApproximately(2.0, Precision);
        intercept.Should().BeApproximately(1.0, Precision);
    }

    [Fact]
    public void LinearTrend_WhenAllPointsShareAnX_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => new[] { (1.0, 2.0), (1.0, 3.0) }.LinearTrend();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void LinearTrend_WhenFewerThanTwoPoints_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<(double X, double Y)>().LinearTrend();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void LinearTrend_WhenPointsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<(double X, double Y)> points = null!;

        // Act
        Action act = () => points.LinearTrend();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("points");
    }
}
