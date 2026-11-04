using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class NumberExtensionsTests
{
    [Theory]
    [InlineData(0, "0th")]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(11, "11th")]
    [InlineData(12, "12th")]
    [InlineData(13, "13th")]
    [InlineData(21, "21st")]
    [InlineData(22, "22nd")]
    [InlineData(23, "23rd")]
    [InlineData(101, "101st")]
    [InlineData(111, "111th")]
    [InlineData(112, "112th")]
    [InlineData(-1, "-1st")]
    [InlineData(-12, "-12th")]
    [InlineData(int.MinValue, "-2147483648th")]
    public void ToOrdinal_WhenCalled_ShouldAppendEnglishSuffix(int number, string expected)
    {
        // Act
        string result = number.ToOrdinal();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(512L, "512 B")]
    [InlineData(1023L, "1023 B")]
    [InlineData(1024L, "1 KB")]
    [InlineData(1536L, "1.5 KB")]
    [InlineData(1048576L, "1 MB")]
    [InlineData(1073741824L, "1 GB")]
    [InlineData(-1536L, "-1.5 KB")]
    [InlineData(long.MaxValue, "8 EB")]
    public void ToFileSize_WhenUsingDefaultDecimals_ShouldUseBinaryUnits(long bytes, string expected)
    {
        // Act
        string result = bytes.ToFileSize();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(1587L, 2, "1.55 KB")]
    [InlineData(1342177280L, 2, "1.25 GB")]
    [InlineData(1536L, 0, "2 KB")]
    [InlineData(1024L, 3, "1 KB")]
    public void ToFileSize_WhenDecimalsGiven_ShouldRoundAndDropTrailingZeros(long bytes, int decimals, string expected)
    {
        // Act
        string result = bytes.ToFileSize(decimals);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToFileSize_WhenCurrentCultureUsesDecimalComma_ShouldStillUseInvariantCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string result = 1536L.ToFileSize();

        // Assert
        result.Should().Be("1.5 KB");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(16)]
    public void ToFileSize_WhenDecimalsOutOfRange_ShouldThrowArgumentOutOfRangeException(int decimals)
    {
        // Act
        Action act = () => 1024L.ToFileSize(decimals);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("decimals");
    }
}
