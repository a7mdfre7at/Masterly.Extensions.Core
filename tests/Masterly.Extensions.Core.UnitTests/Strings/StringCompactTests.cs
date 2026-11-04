using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringCompactTests
{
    [Theory]
    [InlineData("1.3M", 1_300_000)]
    [InlineData("2k", 2_000)]
    [InlineData("1,250", 1_250)]
    [InlineData("3.5B", 3_500_000_000)]
    [InlineData("7", 7)]
    [InlineData("12 K", 12_000)]
    [InlineData("  950  ", 950)]
    [InlineData("1.5t", 1_500_000_000_000)]
    [InlineData("2Qa", 2_000_000_000_000_000)]
    [InlineData("1qi", 1_000_000_000_000_000_000)]
    [InlineData("-1.5K", -1_500)]
    [InlineData("+2M", 2_000_000)]
    [InlineData("1,250,000.5K", 1_250_000_500)]
    [InlineData("0", 0)]
    [InlineData("0.4", 0)]
    [InlineData("0.5", 1)]
    [InlineData("1.2345K", 1_235)]
    [InlineData("9223372036854775807", long.MaxValue)]
    public void FromCompactString_WhenTextIsACompactNumber_ShouldReturnTheNumber(string text, long expected)
    {
        // Act
        long result = text.FromCompactString();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(950)]
    [InlineData(1_500)]
    [InlineData(1_300_000)]
    [InlineData(3_000_000_000)]
    [InlineData(4_000_000_000_000)]
    [InlineData(-2_500_000)]
    public void FromCompactString_WhenTextComesFromToCompactString_ShouldRoundTrip(long number)
    {
        // Act
        long result = number.ToCompactString().FromCompactString();

        // Assert
        result.Should().Be(number);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("K")]
    [InlineData("1.5X")]
    [InlineData("1.5 M B")]
    [InlineData("1,5M")]
    [InlineData("1.2.3K")]
    [InlineData(".5K")]
    [InlineData("5.K")]
    [InlineData("1 000")]
    [InlineData("12,34")]
    [InlineData("1e3")]
    public void FromCompactString_WhenTextIsNotACompactNumber_ShouldThrowFormatException(string text)
    {
        // Act
        Action act = () => text.FromCompactString();

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Theory]
    [InlineData("9223372036854775808")]
    [InlineData("10 Qi")]
    [InlineData("99999999999999 Qi")]
    public void FromCompactString_WhenNumberDoesNotFitInALong_ShouldThrowOverflowException(string text)
    {
        // Act
        Action act = () => text.FromCompactString();

        // Assert
        act.Should().Throw<OverflowException>();
    }

    [Fact]
    public void FromCompactString_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.FromCompactString();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Fact]
    public void FromCompactString_WhenCultureIsGerman_ShouldStillUseTheInvariantSeparators()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        long result = "1,250.5K".FromCompactString();

        // Assert
        result.Should().Be(1_250_500);
    }
}
