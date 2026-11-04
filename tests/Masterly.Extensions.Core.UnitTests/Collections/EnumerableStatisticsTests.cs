using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableStatisticsTests
{
    private const double Precision = 1e-9;

    private static readonly double[] OneToTen = Enumerable.Range(1, 10).Select(value => (double)value).ToArray();

    [Fact]
    public void Median_WhenCountIsOddAndUnsorted_ShouldReturnTheMiddleValue()
    {
        // Act
        double result = new[] { 9.0, 1.0, 5.0 }.Median();

        // Assert
        result.Should().Be(5.0);
    }

    [Fact]
    public void Median_WhenCountIsEvenAndUnsorted_ShouldAverageTheTwoMiddleValues()
    {
        // Act
        double result = new[] { 4.0, 1.0, 3.0, 2.0 }.Median();

        // Assert
        result.Should().Be(2.5);
    }

    [Fact]
    public void Median_WhenThereIsOneValue_ShouldReturnIt()
    {
        // Act
        double result = new[] { 7.5 }.Median();

        // Assert
        result.Should().Be(7.5);
    }

    [Fact]
    public void Median_WhenValuesAreInts_ShouldReturnADoubleAverage()
    {
        // Act
        double result = new[] { 4, 1, 3, 2 }.Median();

        // Assert
        result.Should().Be(2.5);
    }

    [Fact]
    public void Median_WhenValuesAreLongs_ShouldReturnTheMiddleValue()
    {
        // Act
        double result = new[] { 30L, 10L, 20L }.Median();

        // Assert
        result.Should().Be(20.0);
    }

    [Fact]
    public void Median_WhenValuesAreDecimals_ShouldReturnAnExactDecimal()
    {
        // Act
        decimal result = new[] { 0.3m, 0.1m, 0.2m, 0.4m }.Median();

        // Assert
        result.Should().Be(0.25m);
    }

    [Fact]
    public void Median_WhenSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<double>().Median();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Median_WhenIntSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<int>().Median();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Median_WhenDecimalSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<decimal>().Median();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Median_WhenDoubleSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<double> source = null!;

        // Act
        Action act = () => source.Median();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Median_WhenIntSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Median();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Median_WhenLongSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<long> source = null!;

        // Act
        Action act = () => source.Median();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Median_WhenDecimalSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<decimal> source = null!;

        // Act
        Action act = () => source.Median();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Percentile_WhenPercentileIs95_ShouldInterpolateLinearly()
    {
        // Act
        double result = OneToTen.Percentile(95);

        // Assert
        // rank = 0.95 * (10 - 1) = 8.55 → 9 + (10 - 9) * 0.55
        result.Should().BeApproximately(9.55, Precision);
    }

    [Fact]
    public void Percentile_WhenPercentileIs25_ShouldMatchExcelPercentileInc()
    {
        // Act
        double result = new[] { 4.0, 3.0, 2.0, 1.0 }.Percentile(25);

        // Assert
        result.Should().BeApproximately(1.75, Precision);
    }

    [Fact]
    public void Percentile_WhenPercentileIsZero_ShouldReturnTheMinimum()
    {
        // Act
        double result = new[] { 5.0, -2.0, 9.0 }.Percentile(0);

        // Assert
        result.Should().Be(-2.0);
    }

    [Fact]
    public void Percentile_WhenPercentileIs100_ShouldReturnTheMaximum()
    {
        // Act
        double result = new[] { 5.0, -2.0, 9.0 }.Percentile(100);

        // Assert
        result.Should().Be(9.0);
    }

    [Fact]
    public void Percentile_WhenPercentileIs50_ShouldEqualTheMedian()
    {
        // Arrange
        double[] values = { 8.0, 3.0, 1.0, 6.0 };

        // Act
        double result = values.Percentile(50);

        // Assert
        result.Should().Be(values.Median());
    }

    [Fact]
    public void Percentile_WhenThereIsOneValue_ShouldReturnItForAnyPercentile()
    {
        // Act
        double result = new[] { 42.0 }.Percentile(95);

        // Assert
        result.Should().Be(42.0);
    }

    [Fact]
    public void Percentile_WhenValuesAreInts_ShouldInterpolate()
    {
        // Act
        double result = Enumerable.Range(1, 10).Percentile(95);

        // Assert
        result.Should().BeApproximately(9.55, Precision);
    }

    [Fact]
    public void Percentile_WhenValuesAreLongs_ShouldInterpolate()
    {
        // Act
        double result = new[] { 10L, 20L }.Percentile(25);

        // Assert
        result.Should().BeApproximately(12.5, Precision);
    }

    [Fact]
    public void Percentile_WhenValuesAreDecimals_ShouldReturnAnExactDecimal()
    {
        // Act
        decimal result = new[] { 10m, 20m, 30m, 40m }.Percentile(50);

        // Assert
        result.Should().Be(25m);
    }

    [Fact]
    public void Percentile_WhenDecimalPercentileIs95_ShouldInterpolate()
    {
        // Act
        decimal result = Enumerable.Range(1, 10).Select(value => (decimal)value).Percentile(95);

        // Assert
        result.Should().BeApproximately(9.55m, 0.000000001m);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(-0.001)]
    [InlineData(100.001)]
    public void Percentile_WhenPercentileIsOutOfRange_ShouldThrowArgumentOutOfRangeException(double percentile)
    {
        // Act
        Action act = () => OneToTen.Percentile(percentile);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("percentile");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Percentile_WhenDecimalPercentileIsOutOfRange_ShouldThrowArgumentOutOfRangeException(double percentile)
    {
        // Act
        Action act = () => new[] { 1m }.Percentile(percentile);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("percentile");
    }

    [Fact]
    public void Percentile_WhenIntPercentileIsOutOfRange_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => new[] { 1 }.Percentile(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("percentile");
    }

    [Fact]
    public void Percentile_WhenPercentileIsNaN_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => OneToTen.Percentile(double.NaN);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("percentile");
    }

    [Fact]
    public void Percentile_WhenSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<double>().Percentile(50);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Percentile_WhenLongSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<long>().Percentile(50);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Percentile_WhenDecimalSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<decimal>().Percentile(50);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Percentile_WhenDoubleSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<double> source = null!;

        // Act
        Action act = () => source.Percentile(50);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Percentile_WhenIntSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Percentile(50);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Percentile_WhenLongSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<long> source = null!;

        // Act
        Action act = () => source.Percentile(50);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Percentile_WhenDecimalSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<decimal> source = null!;

        // Act
        Action act = () => source.Percentile(50);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void StandardDeviation_WhenValuesAreDoubles_ShouldReturnThePopulationStandardDeviation()
    {
        // Act
        double result = new[] { 2.0, 4.0, 4.0, 4.0, 5.0, 5.0, 7.0, 9.0 }.StandardDeviation();

        // Assert
        result.Should().BeApproximately(2.0, Precision);
    }

    [Fact]
    public void StandardDeviation_WhenValuesAreInts_ShouldReturnThePopulationStandardDeviation()
    {
        // Act
        double result = new[] { 9, 2, 5, 4, 4, 7, 4, 5 }.StandardDeviation();

        // Assert
        result.Should().BeApproximately(2.0, Precision);
    }

    [Fact]
    public void StandardDeviation_WhenValuesAreLongs_ShouldReturnThePopulationStandardDeviation()
    {
        // Act
        double result = new[] { 2L, 4L, 4L, 4L, 5L, 5L, 7L, 9L }.StandardDeviation();

        // Assert
        result.Should().BeApproximately(2.0, Precision);
    }

    [Fact]
    public void StandardDeviation_WhenValuesAreDecimals_ShouldReturnThePopulationStandardDeviation()
    {
        // Act
        double result = new[] { 2m, 4m, 4m, 4m, 5m, 5m, 7m, 9m }.StandardDeviation();

        // Assert
        result.Should().BeApproximately(2.0, Precision);
    }

    [Fact]
    public void StandardDeviation_WhenThereIsOneValue_ShouldReturnZero()
    {
        // Act
        double result = new[] { 3.5 }.StandardDeviation();

        // Assert
        result.Should().Be(0.0);
    }

    [Fact]
    public void StandardDeviation_WhenAllValuesAreEqual_ShouldReturnZero()
    {
        // Act
        double result = new[] { 4, 4, 4 }.StandardDeviation();

        // Assert
        result.Should().Be(0.0);
    }

    [Fact]
    public void StandardDeviation_WhenSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<double>().StandardDeviation();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void StandardDeviation_WhenIntSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<int>().StandardDeviation();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void StandardDeviation_WhenDecimalSourceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<decimal>().StandardDeviation();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void StandardDeviation_WhenDoubleSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<double> source = null!;

        // Act
        Action act = () => source.StandardDeviation();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void StandardDeviation_WhenIntSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.StandardDeviation();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void StandardDeviation_WhenLongSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<long> source = null!;

        // Act
        Action act = () => source.StandardDeviation();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void StandardDeviation_WhenDecimalSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<decimal> source = null!;

        // Act
        Action act = () => source.StandardDeviation();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }
}
