using System;
using System.Collections.Generic;
using System.Globalization;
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

    [Theory]
    [InlineData("19.97", "0.05", "19.95")]
    [InlineData("19.975", "0.05", "20.00")]
    [InlineData("19.974", "0.05", "19.95")]
    [InlineData("17", "5", "15")]
    [InlineData("17.5", "5", "20")]
    [InlineData("12.5", "5", "15")]
    [InlineData("-17", "5", "-15")]
    [InlineData("-17.5", "5", "-20")]
    [InlineData("-19.97", "0.05", "-19.95")]
    [InlineData("0", "0.25", "0")]
    [InlineData("7", "6", "6")]
    [InlineData("9", "6", "12")]
    [InlineData("2.5", "1", "3")]
    [InlineData("-2.5", "1", "-3")]
    [InlineData("1.4", "1", "1")]
    public void RoundToDecimal_WhenCalled_ShouldRoundToTheNearestMultipleWithHalvesAwayFromZero(
        string value,
        string step,
        string expected)
    {
        // Arrange
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
        decimal multiple = decimal.Parse(step, CultureInfo.InvariantCulture);

        // Act
        decimal result = number.RoundTo(multiple);

        // Assert
        result.Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("2.5")]
    [InlineData("3.5")]
    [InlineData("-0.5")]
    [InlineData("10.49")]
    public void RoundToDecimal_WhenStepIsOne_ShouldMatchMathRoundAwayFromZero(string value)
    {
        // Arrange
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);

        // Act
        decimal result = number.RoundTo(1m);

        // Assert
        result.Should().Be(Math.Round(number, MidpointRounding.AwayFromZero));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.05")]
    public void RoundToDecimal_WhenStepIsNotPositive_ShouldThrowArgumentOutOfRangeException(string step)
    {
        // Arrange
        decimal multiple = decimal.Parse(step, CultureInfo.InvariantCulture);

        // Act
        Action act = () => 10m.RoundTo(multiple);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("step");
    }

    [Theory]
    [InlineData("10000000000000000000000000000", "0.01", "10000000000000000000000000000")]
    [InlineData("79228162514264337593543950335", "1", "79228162514264337593543950335")]
    [InlineData("79228162514264337593543950335", "100", "79228162514264337593543950300")]
    [InlineData("-79228162514264337593543950335", "100", "-79228162514264337593543950300")]
    [InlineData("79228162514264337593543950335", "0.01", "79228162514264337593543950335")]
    public void RoundToDecimal_WhenValueIsNearTheDecimalRangeAndResultFits_ShouldNotOverflow(
        string value,
        string step,
        string expected)
    {
        // Arrange
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
        decimal multiple = decimal.Parse(step, CultureInfo.InvariantCulture);

        // Act
        decimal result = number.RoundTo(multiple);

        // Assert
        result.Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("400304354124696751496930287.2", "0.125", "400304354124696751496930287.25")]
    [InlineData("3020594274097831996091931779.4", "0.25", "3020594274097831996091931779.5")]
    [InlineData("7922816251426433759354395033.4", "0.25", "7922816251426433759354395033.5")]
    [InlineData("7520711665616400979415353977.3", "5", "7520711665616400979415353975")]
    [InlineData("995946444340508655390741525.8", "0.42", "995946444340508655390741525.6")]
    [InlineData("11.8", "2.0321874762775939267310716195", "12.193124857665563560386429717")]
    [InlineData("77.53", "0.4170250971378106197528431285", "77.566668067632775274028821901")]
    public void RoundToDecimal_WhenTheExactMultipleNeedsAllTheDecimalDigits_ShouldReturnItExactly(
        string value,
        string step,
        string expected)
    {
        // Arrange
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
        decimal multiple = decimal.Parse(step, CultureInfo.InvariantCulture);

        // Act
        decimal result = number.RoundTo(multiple);

        // Assert
        result.Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
        (result % multiple).Should().Be(0m);
    }

    [Theory]
    [InlineData("19.974", "0.05", "19.95")]
    [InlineData("19.975", "0.05", "20.00")]
    [InlineData("10.49", "1", "10")]
    [InlineData("-17.5", "5", "-20")]
    public void RoundToDecimal_WhenValueHasMoreDecimalsThanTheStep_ShouldHaveTheStepsDecimals(
        string value,
        string step,
        string expected)
    {
        // Arrange
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
        decimal multiple = decimal.Parse(step, CultureInfo.InvariantCulture);

        // Act
        decimal result = number.RoundTo(multiple);

        // Assert
        result.ToString(CultureInfo.InvariantCulture).Should().Be(expected);
    }

    [Theory]
    [InlineData("79228162514264337593543950335")]
    [InlineData("-79228162514264337593543950335")]
    public void RoundToDecimal_WhenNearestMultipleIsOutsideTheDecimalRange_ShouldThrowOverflowException(string value)
    {
        // Arrange
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);

        // Act
        Action act = () => number.RoundTo(10m);

        // Assert
        act.Should().Throw<OverflowException>();
    }

    [Theory]
    [InlineData(17, 5, 15)]
    [InlineData(18, 5, 20)]
    [InlineData(15, 10, 20)]
    [InlineData(-15, 10, -20)]
    [InlineData(-14, 10, -10)]
    [InlineData(7, 6, 6)]
    [InlineData(9, 6, 12)]
    [InlineData(0, 6, 0)]
    [InlineData(3, int.MaxValue, 0)]
    [InlineData(2147483644, 10, 2147483640)]
    [InlineData(int.MaxValue, 1, int.MaxValue)]
    [InlineData(int.MinValue, 16, int.MinValue)]
    public void RoundToInt_WhenCalled_ShouldRoundToTheNearestMultipleWithHalvesAwayFromZero(
        int value,
        int step,
        int expected)
    {
        // Act
        int result = value.RoundTo(step);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-6)]
    public void RoundToInt_WhenStepIsNotPositive_ShouldThrowArgumentOutOfRangeException(int step)
    {
        // Act
        Action act = () => 10.RoundTo(step);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("step");
    }

    [Theory]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void RoundToInt_WhenNearestMultipleIsOutsideTheIntRange_ShouldThrowOverflowException(int value)
    {
        // Act
        Action act = () => value.RoundTo(10);

        // Assert
        act.Should().Throw<OverflowException>();
    }

    [Theory]
    [InlineData(1_234_567L, 1000L, 1_235_000L)]
    [InlineData(1_234_499L, 1000L, 1_234_000L)]
    [InlineData(-1_500L, 1000L, -2_000L)]
    [InlineData(4_000_000_000L, 3L, 3_999_999_999L)]
    [InlineData(long.MaxValue, 1L, long.MaxValue)]
    [InlineData(long.MinValue, 2L, long.MinValue)]
    [InlineData(long.MinValue, long.MaxValue, -long.MaxValue)]
    public void RoundToLong_WhenCalled_ShouldRoundToTheNearestMultipleWithHalvesAwayFromZero(
        long value,
        long step,
        long expected)
    {
        // Act
        long result = value.RoundTo(step);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1000L)]
    public void RoundToLong_WhenStepIsNotPositive_ShouldThrowArgumentOutOfRangeException(long step)
    {
        // Act
        Action act = () => 10L.RoundTo(step);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("step");
    }

    [Theory]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    public void RoundToLong_WhenNearestMultipleIsOutsideTheLongRange_ShouldThrowOverflowException(long value)
    {
        // Act
        Action act = () => value.RoundTo(10L);

        // Assert
        act.Should().Throw<OverflowException>();
    }

    [Theory]
    [InlineData(19.97, 0.05, 19.95)]
    [InlineData(17.0, 5.0, 15.0)]
    [InlineData(17.5, 5.0, 20.0)]
    [InlineData(-17.5, 5.0, -20.0)]
    [InlineData(52.0, 15.0, 45.0)]
    [InlineData(53.0, 15.0, 60.0)]
    [InlineData(0.26, 0.25, 0.25)]
    public void RoundToDouble_WhenCalled_ShouldRoundToTheNearestMultiple(double value, double step, double expected)
    {
        // Act
        double result = value.RoundTo(step);

        // Assert
        result.Should().BeApproximately(expected, 1e-9);
    }

    [Theory]
    [InlineData(double.MaxValue, 0.5, double.MaxValue)]
    [InlineData(1E+308, 0.5, 1E+308)]
    [InlineData(-1E+308, 0.5, -1E+308)]
    [InlineData(double.MaxValue, 3.0, double.MaxValue)]
    [InlineData(1E+300, 1E-10, 1E+300)]
    public void RoundToDouble_WhenValueDividedByStepOverflows_ShouldReturnTheFiniteNearestMultiple(
        double value,
        double step,
        double expected)
    {
        // Act
        double result = value.RoundTo(step);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(1.0, 1.0)]
    [InlineData(-2.5, -2.5)]
    [InlineData(4.9406564584124654E-324, 4.9406564584124654E-324)]
    public void RoundToDouble_WhenStepIsEpsilon_ShouldReturnTheValueUnchanged(double value, double expected)
    {
        // Act
        double result = value.RoundTo(double.Epsilon);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void RoundToDouble_WhenStepIsEpsilonAndValueIsHalfwayBetweenTwoMultiples_ShouldRoundAwayFromZero()
    {
        // Arrange
        double step = double.Epsilon * 2;

        // Act
        double result = double.Epsilon.RoundTo(step);

        // Assert
        result.Should().Be(step);
    }

    [Theory]
    [InlineData(double.MaxValue, double.PositiveInfinity)]
    [InlineData(1.6E+308, double.PositiveInfinity)]
    [InlineData(-1.6E+308, double.NegativeInfinity)]
    public void RoundToDouble_WhenNearestMultipleIsBeyondTheDoubleRange_ShouldReturnInfinity(
        double value,
        double expected)
    {
        // Arrange
        double step = 1E+308;

        // Act
        double result = value.RoundTo(step);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RoundToDouble_WhenValueIsNotFinite_ShouldReturnTheValue(double value)
    {
        // Act
        double result = value.RoundTo(0.5);

        // Assert
        result.Should().Be(value);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RoundToDouble_WhenStepIsNotAPositiveNumber_ShouldThrowArgumentOutOfRangeException(double step)
    {
        // Act
        Action act = () => 10.0.RoundTo(step);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("step");
    }
}
