using System;
using System.Globalization;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class NumberFractionTests
{
    [Theory]
    [InlineData(0.75, "3/4")]
    [InlineData(1.75, "1 3/4")]
    [InlineData(2.0, "2")]
    [InlineData(-0.5, "-1/2")]
    [InlineData(0.0, "0")]
    [InlineData(0.3333, "1/3")]
    [InlineData(3.14159, "3 16/113")]
    [InlineData(0.5, "1/2")]
    [InlineData(0.1, "1/10")]
    [InlineData(0.125, "1/8")]
    [InlineData(2.5, "2 1/2")]
    [InlineData(-2.25, "-2 1/4")]
    [InlineData(0.0004, "0")]
    [InlineData(0.0006, "1/1000")]
    [InlineData(0.9999, "1")]
    [InlineData(1.9996, "2")]
    [InlineData(-0.9999, "-1")]
    [InlineData(123456789.5, "123456789 1/2")]
    public void ToFraction_WhenDouble_ShouldWriteTheClosestMixedFraction(double value, string expected)
    {
        // Act
        string result = value.ToFraction();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToFraction_WhenDoubleIsNegativeZero_ShouldWriteZeroWithoutSign()
    {
        // Act
        string result = (-0.0).ToFraction();

        // Assert
        result.Should().Be("0");
    }

    [Fact]
    public void ToFraction_WhenDoubleHasBinaryNoise_ShouldStillFindTheSimpleFraction()
    {
        // Act
        string result = (0.1 + 0.2).ToFraction();

        // Assert
        result.Should().Be("3/10");
    }

    [Theory]
    [InlineData(3.14159, 10, "3 1/7")]
    [InlineData(3.14159, 100, "3 14/99")]
    [InlineData(3.14159, 1000, "3 16/113")]
    [InlineData(0.3333, 10, "1/3")]
    [InlineData(0.9999, 10, "1")]
    [InlineData(0.75, 1, "1")]
    [InlineData(0.25, 1, "0")]
    [InlineData(0.5, 2, "1/2")]
    [InlineData(2.0, 1, "2")]
    public void ToFraction_WhenDoubleWithMaxDenominator_ShouldBoundTheDenominator(
        double value,
        int maxDenominator,
        string expected)
    {
        // Act
        string result = value.ToFraction(maxDenominator);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void ToFraction_WhenDoubleIsNotFinite_ShouldThrowArgumentException(double value)
    {
        // Act
        Action act = () => value.ToFraction();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("value");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToFraction_WhenDoubleMaxDenominatorIsNotPositive_ShouldThrowArgumentOutOfRangeException(
        int maxDenominator)
    {
        // Act
        Action act = () => 0.5.ToFraction(maxDenominator);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxDenominator");
    }

    [Fact]
    public void ToFraction_WhenDoubleIsHuge_ShouldWriteTheWholeNumber()
    {
        // Act
        string result = 1e18.ToFraction();

        // Assert
        result.Should().Be("1000000000000000000");
    }

    [Theory]
    [InlineData("0.75", "3/4")]
    [InlineData("1.75", "1 3/4")]
    [InlineData("2", "2")]
    [InlineData("-0.5", "-1/2")]
    [InlineData("0", "0")]
    [InlineData("0.3333", "1/3")]
    [InlineData("3.14159", "3 16/113")]
    [InlineData("0.3333333333333333333333333333", "1/3")]
    [InlineData("0.6666666666666666666666666667", "2/3")]
    [InlineData("79228162514264337593543950335", "79228162514264337593543950335")]
    [InlineData("-79228162514264337593543950335", "-79228162514264337593543950335")]
    public void ToFraction_WhenDecimal_ShouldWriteTheClosestMixedFraction(string text, string expected)
    {
        // Arrange
        decimal value = decimal.Parse(text, CultureInfo.InvariantCulture);

        // Act
        string result = value.ToFraction();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("3.14159", 10, "3 1/7")]
    [InlineData("0.9999", 10, "1")]
    [InlineData("0.4", 1, "0")]
    [InlineData("0.6", 1, "1")]
    public void ToFraction_WhenDecimalWithMaxDenominator_ShouldBoundTheDenominator(
        string text,
        int maxDenominator,
        string expected)
    {
        // Arrange
        decimal value = decimal.Parse(text, CultureInfo.InvariantCulture);

        // Act
        string result = value.ToFraction(maxDenominator);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToFraction_WhenDecimalMaxDenominatorIsNotPositive_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 0.5m.ToFraction(0);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxDenominator");
    }

    [Fact]
    public void ToFraction_WhenCultureIsGerman_ShouldUseInvariantFormatting()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string fromDouble = (-1234.5).ToFraction();
        string fromDecimal = (-1234.5m).ToFraction();

        // Assert
        fromDouble.Should().Be("-1234 1/2");
        fromDecimal.Should().Be("-1234 1/2");
    }
}
