using System;
using System.Collections.Generic;
using System.Linq;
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

    [Theory]
    [InlineData(3_500_000, "3.3 MB")]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(-1536, "-1.5 KB")]
    [InlineData(int.MaxValue, "2 GB")]
    public void ToFileSizeOfInt_WhenUsingDefaultDecimals_ShouldUseBinaryUnits(int bytes, string expected)
    {
        // Act
        string result = bytes.ToFileSize();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(3_500_000, 2, "3.34 MB")]
    [InlineData(1536, 0, "2 KB")]
    [InlineData(1024, 3, "1 KB")]
    public void ToFileSizeOfInt_WhenDecimalsGiven_ShouldRoundAndDropTrailingZeros(
        int bytes,
        int decimals,
        string expected)
    {
        // Act
        string result = bytes.ToFileSize(decimals);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(16)]
    public void ToFileSizeOfInt_WhenDecimalsOutOfRange_ShouldThrowArgumentOutOfRangeException(int decimals)
    {
        // Act
        Action act = () => 1024.ToFileSize(decimals);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("decimals");
    }

    [Theory]
    [InlineData(1, "I")]
    [InlineData(4, "IV")]
    [InlineData(9, "IX")]
    [InlineData(14, "XIV")]
    [InlineData(40, "XL")]
    [InlineData(90, "XC")]
    [InlineData(400, "CD")]
    [InlineData(1994, "MCMXCIV")]
    [InlineData(2024, "MMXXIV")]
    [InlineData(3999, "MMMCMXCIX")]
    public void ToRoman_WhenNumberIsInRange_ShouldReturnStandardNumeral(int number, string expected)
    {
        // Act
        string result = number.ToRoman();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4000)]
    public void ToRoman_WhenNumberIsOutOfRange_ShouldThrowArgumentOutOfRangeException(int number)
    {
        // Act
        Action act = () => number.ToRoman();

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("number");
    }

    [Fact]
    public void ToRoman_WhenRoundTrippedThroughFromRoman_ShouldReturnEveryNumberFrom1To3999()
    {
        // Act
        IEnumerable<int> result = Enumerable.Range(1, 3999).Select(number => number.ToRoman().FromRoman());

        // Assert
        result.Should().Equal(Enumerable.Range(1, 3999));
    }

    [Theory]
    [InlineData(0, "zero")]
    [InlineData(7, "seven")]
    [InlineData(13, "thirteen")]
    [InlineData(20, "twenty")]
    [InlineData(21, "twenty-one")]
    [InlineData(100, "one hundred")]
    [InlineData(101, "one hundred one")]
    [InlineData(123, "one hundred twenty-three")]
    [InlineData(999, "nine hundred ninety-nine")]
    [InlineData(1000, "one thousand")]
    [InlineData(1001, "one thousand one")]
    [InlineData(1_000_000, "one million")]
    [InlineData(1_000_001, "one million one")]
    [InlineData(-5, "minus five")]
    [InlineData(
        int.MaxValue,
        "two billion one hundred forty-seven million four hundred eighty-three thousand six hundred forty-seven")]
    [InlineData(
        int.MinValue,
        "minus two billion one hundred forty-seven million four hundred eighty-three thousand six hundred forty-eight")]
    public void ToWordsOfInt_WhenCalled_ShouldWriteTheNumberInEnglish(int number, string expected)
    {
        // Act
        string result = number.ToWords();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0L, "zero")]
    [InlineData(21L, "twenty-one")]
    [InlineData(1_000_001L, "one million one")]
    [InlineData(5_000_000_000L, "five billion")]
    [InlineData(-1_000_000_000_000L, "minus one trillion")]
    [InlineData(2_000_000_000_000_000_017L, "two quintillion seventeen")]
    public void ToWordsOfLong_WhenCalled_ShouldWriteTheNumberInEnglish(long number, string expected)
    {
        // Act
        string result = number.ToWords();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToWordsOfLong_WhenNumberIsMaxValue_ShouldWriteEveryGroup()
    {
        // Act
        string result = long.MaxValue.ToWords();

        // Assert
        result.Should().Be(
            "nine quintillion two hundred twenty-three quadrillion three hundred seventy-two trillion "
            + "thirty-six billion eight hundred fifty-four million seven hundred seventy-five thousand "
            + "eight hundred seven");
    }

    [Fact]
    public void ToWordsOfLong_WhenNumberIsMinValue_ShouldWriteTheMagnitudeWithMinus()
    {
        // Act
        string result = long.MinValue.ToWords();

        // Assert
        result.Should().Be(
            "minus nine quintillion two hundred twenty-three quadrillion three hundred seventy-two trillion "
            + "thirty-six billion eight hundred fifty-four million seven hundred seventy-five thousand "
            + "eight hundred eight");
    }

    [Theory]
    [InlineData(0, "0")]
    [InlineData(950, "950")]
    [InlineData(999, "999")]
    [InlineData(1000, "1K")]
    [InlineData(1049, "1K")]
    [InlineData(1250, "1.3K")]
    [InlineData(1500, "1.5K")]
    [InlineData(999_949, "999.9K")]
    [InlineData(999_950, "1M")]
    [InlineData(1_250_000, "1.3M")]
    [InlineData(-1500, "-1.5K")]
    [InlineData(-999, "-999")]
    [InlineData(int.MaxValue, "2.1B")]
    [InlineData(int.MinValue, "-2.1B")]
    public void ToCompactString_WhenNumberIsAnInt_ShouldShortenIt(int number, string expected)
    {
        // Act
        string result = number.ToCompactString();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0L, "0")]
    [InlineData(1500L, "1.5K")]
    [InlineData(3_000_000_000L, "3B")]
    [InlineData(4_000_000_000_000L, "4T")]
    [InlineData(1_500_000_000_000_000L, "1.5Qa")]
    [InlineData(2_000_000_000_000_000_000L, "2Qi")]
    [InlineData(999_950_000_000_000_000L, "1Qi")]
    [InlineData(-3_000_000_000L, "-3B")]
    [InlineData(long.MaxValue, "9.2Qi")]
    [InlineData(long.MinValue, "-9.2Qi")]
    public void ToCompactString_WhenNumberIsALong_ShouldShortenIt(long number, string expected)
    {
        // Act
        string result = number.ToCompactString();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToCompactString_WhenCultureIsGerman_ShouldUseTheInvariantDecimalPoint()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string result = 1500.ToCompactString();

        // Assert
        result.Should().Be("1.5K");
    }
}
