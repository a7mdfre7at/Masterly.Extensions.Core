using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class NumberArithmeticTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(-4, true)]
    [InlineData(int.MinValue, true)]
    [InlineData(1, false)]
    [InlineData(-3, false)]
    [InlineData(int.MaxValue, false)]
    public void IsEvenAndIsOdd_WhenInt_ShouldBeComplementary(int value, bool expectedEven)
    {
        // Act
        bool even = value.IsEven();
        bool odd = value.IsOdd();

        // Assert
        even.Should().Be(expectedEven);
        odd.Should().Be(!expectedEven);
    }

    [Theory]
    [InlineData(0L, true)]
    [InlineData(10L, true)]
    [InlineData(long.MinValue, true)]
    [InlineData(7L, false)]
    [InlineData(-9L, false)]
    [InlineData(long.MaxValue, false)]
    public void IsEvenAndIsOdd_WhenLong_ShouldBeComplementary(long value, bool expectedEven)
    {
        // Act
        bool even = value.IsEven();
        bool odd = value.IsOdd();

        // Assert
        even.Should().Be(expectedEven);
        odd.Should().Be(!expectedEven);
    }

    [Theory]
    [InlineData(25, 200, 12.5)]
    [InlineData(0, 5, 0)]
    [InlineData(200, 200, 100)]
    [InlineData(300, 200, 150)]
    [InlineData(50, -200, -25)]
    public void PercentOf_WhenInt_ShouldReturnPercentageAsDouble(int value, int total, double expected)
    {
        // Act
        double result = value.PercentOf(total);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void PercentOf_WhenIntDoesNotDivideEvenly_ShouldNotRound()
    {
        // Act
        double result = 1.PercentOf(3);

        // Assert
        result.Should().BeApproximately(33.3333, 0.0001);
    }

    [Fact]
    public void PercentOf_WhenIntTotalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 5.PercentOf(0);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("total");
    }

    [Fact]
    public void PercentOf_WhenDecimal_ShouldReturnExactPercentage()
    {
        // Act
        decimal result = 12.5m.PercentOf(50m);

        // Assert
        result.Should().Be(25m);
    }

    [Fact]
    public void PercentOf_WhenDecimalTotalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 12.5m.PercentOf(0m);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("total");
    }

    [Fact]
    public void PercentOf_WhenDouble_ShouldReturnPercentage()
    {
        // Act
        double result = 0.5.PercentOf(2.0);

        // Assert
        result.Should().Be(25d);
    }

    [Fact]
    public void PercentOf_WhenDoubleTotalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 0.5.PercentOf(0d);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("total");
    }

    [Theory]
    [InlineData(0, "zeroth")]
    [InlineData(1, "first")]
    [InlineData(2, "second")]
    [InlineData(3, "third")]
    [InlineData(4, "fourth")]
    [InlineData(5, "fifth")]
    [InlineData(8, "eighth")]
    [InlineData(9, "ninth")]
    [InlineData(10, "tenth")]
    [InlineData(11, "eleventh")]
    [InlineData(12, "twelfth")]
    [InlineData(13, "thirteenth")]
    [InlineData(20, "twentieth")]
    [InlineData(21, "twenty-first")]
    [InlineData(22, "twenty-second")]
    [InlineData(23, "twenty-third")]
    [InlineData(25, "twenty-fifth")]
    [InlineData(30, "thirtieth")]
    [InlineData(42, "forty-second")]
    [InlineData(99, "ninety-ninth")]
    [InlineData(100, "one hundredth")]
    [InlineData(101, "one hundred first")]
    [InlineData(111, "one hundred eleventh")]
    [InlineData(120, "one hundred twentieth")]
    [InlineData(1000, "one thousandth")]
    [InlineData(1001, "one thousand first")]
    [InlineData(2500, "two thousand five hundredth")]
    [InlineData(1_000_000, "one millionth")]
    [InlineData(1_000_012, "one million twelfth")]
    public void ToOrdinalWords_WhenCalled_ShouldWriteEnglishOrdinal(int number, string expected)
    {
        // Act
        string result = number.ToOrdinalWords();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToOrdinalWords_WhenMaxValue_ShouldOrdinalizeOnlyTheLastWord()
    {
        // Act
        string result = int.MaxValue.ToOrdinalWords();

        // Assert
        result.Should().Be(
            "two billion one hundred forty-seven million four hundred eighty-three thousand six hundred forty-seventh");
    }

    [Fact]
    public void ToOrdinalWords_WhenNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => (-1).ToOrdinalWords();

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("number");
    }

    [Theory]
    [InlineData(1234, new[] { 1, 2, 3, 4 })]
    [InlineData(0, new[] { 0 })]
    [InlineData(7, new[] { 7 })]
    [InlineData(-907, new[] { 9, 0, 7 })]
    [InlineData(1000, new[] { 1, 0, 0, 0 })]
    [InlineData(int.MinValue, new[] { 2, 1, 4, 7, 4, 8, 3, 6, 4, 8 })]
    public void Digits_WhenInt_ShouldReturnDigitsMostSignificantFirst(int value, int[] expected)
    {
        // Act
        IReadOnlyList<int> result = value.Digits();

        // Assert
        result.Should().Equal(expected);
    }

    [Theory]
    [InlineData(10L, new[] { 1, 0 })]
    [InlineData(-5L, new[] { 5 })]
    [InlineData(long.MinValue, new[] { 9, 2, 2, 3, 3, 7, 2, 0, 3, 6, 8, 5, 4, 7, 7, 5, 8, 0, 8 })]
    public void Digits_WhenLong_ShouldReturnDigitsMostSignificantFirst(long value, int[] expected)
    {
        // Act
        IReadOnlyList<int> result = value.Digits();

        // Assert
        result.Should().Equal(expected);
    }

    [Theory]
    [InlineData(1234, 10)]
    [InlineData(-99, 18)]
    [InlineData(0, 0)]
    [InlineData(int.MinValue, 47)]
    public void DigitSum_WhenInt_ShouldAddDigitsIgnoringSign(int value, int expected)
    {
        // Act
        int result = value.DigitSum();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(1234L, 10)]
    [InlineData(long.MaxValue, 88)]
    [InlineData(long.MinValue, 89)]
    public void DigitSum_WhenLong_ShouldAddDigitsIgnoringSign(long value, int expected)
    {
        // Act
        int result = value.DigitSum();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0.5, 0, 1, 0, 100, 50)]
    [InlineData(0, 0, 1, 0, 100, 0)]
    [InlineData(1, 0, 1, 0, 100, 100)]
    [InlineData(100, 0, 100, 32, 212, 212)]
    [InlineData(2, 0, 1, 0, 100, 200)]
    [InlineData(-0.5, 0, 1, 0, 100, -50)]
    [InlineData(0.25, 0, 1, 100, 0, 75)]
    [InlineData(5, 10, 0, 0, 1, 0.5)]
    public void Rescale_WhenCalled_ShouldMapLinearly(
        double value,
        double fromMin,
        double fromMax,
        double toMin,
        double toMax,
        double expected)
    {
        // Act
        double result = value.Rescale(fromMin, fromMax, toMin, toMax);

        // Assert
        result.Should().BeApproximately(expected, 1e-9);
    }

    [Fact]
    public void Rescale_WhenConvertingCelsiusToFahrenheit_ShouldMatchFormula()
    {
        // Act
        double result = 37.0.Rescale(0, 100, 32, 212);

        // Assert
        result.Should().BeApproximately(98.6, 1e-9);
    }

    [Fact]
    public void Rescale_WhenSourceRangeIsEmpty_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => 1.0.Rescale(5, 5, 0, 100);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("fromMax");
    }
}
