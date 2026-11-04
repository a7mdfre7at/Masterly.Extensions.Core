using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class ComparableExtensionsTests
{
    [Theory]
    [InlineData(5, 1, 10, true)]
    [InlineData(1, 1, 10, true)]
    [InlineData(10, 1, 10, true)]
    [InlineData(0, 1, 10, false)]
    [InlineData(11, 1, 10, false)]
    public void IsBetween_WhenCalled_ShouldTreatBoundsAsInclusive(int value, int min, int max, bool expected)
    {
        // Act
        bool result = value.IsBetween(min, max);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsBetween_WhenValueIsDate_ShouldCompareDates()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15);

        // Act
        bool result = value.IsBetween(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31));

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBetween_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string value = null!;

        // Act
        Action act = () => value.IsBetween("a", "z");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Theory]
    [InlineData(150, 0, 100, 100)]
    [InlineData(-5, 0, 100, 0)]
    [InlineData(50, 0, 100, 50)]
    [InlineData(0, 0, 100, 0)]
    [InlineData(7, 7, 7, 7)]
    public void Clamp_WhenCalled_ShouldLimitValueToRange(int value, int min, int max, int expected)
    {
        // Act
        int result = value.Clamp(min, max);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Clamp_WhenValueIsString_ShouldUseStringOrdering()
    {
        // Act
        string result = "m".Clamp("a", "f");

        // Assert
        result.Should().Be("f");
    }

    [Fact]
    public void Clamp_WhenMinIsGreaterThanMax_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => 5.Clamp(10, 1);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("min");
    }

    [Fact]
    public void Clamp_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string value = null!;

        // Act
        Action act = () => value.Clamp("a", "z");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Fact]
    public void Clamp_WhenMinIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "m".Clamp(null!, "z");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("min");
    }
}
