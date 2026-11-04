using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Time;

public sealed class TimeSpanRoundingTests
{
    [Theory]
    [InlineData(100, 120)]
    [InlineData(80, 60)]
    [InlineData(90, 120)]
    [InlineData(-80, -60)]
    [InlineData(-100, -120)]
    [InlineData(-90, -120)]
    [InlineData(120, 120)]
    [InlineData(0, 0)]
    public void RoundTo_WhenOneMinute_ShouldRoundHalfAwayFromZero(int seconds, int expectedSeconds)
    {
        // Arrange
        TimeSpan value = TimeSpan.FromSeconds(seconds);

        // Act
        TimeSpan result = value.RoundTo(1.Minutes());

        // Assert
        result.Should().Be(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public void RoundTo_WhenIntervalIsLargerThanValue_ShouldRoundToZeroOrInterval()
    {
        // Arrange
        TimeSpan small = 10.Minutes();
        TimeSpan large = 50.Minutes();

        // Act
        TimeSpan smallResult = small.RoundTo(1.Hours());
        TimeSpan largeResult = large.RoundTo(1.Hours());

        // Assert
        smallResult.Should().Be(TimeSpan.Zero);
        largeResult.Should().Be(1.Hours());
    }

    [Fact]
    public void RoundTo_WhenIntervalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().RoundTo(TimeSpan.Zero);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("interval");
    }

    [Fact]
    public void RoundTo_WhenIntervalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().RoundTo(-1.Minutes());

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("interval");
    }

    [Theory]
    [InlineData(100, 60)]
    [InlineData(119, 60)]
    [InlineData(120, 120)]
    [InlineData(-100, -120)]
    [InlineData(-1, -60)]
    [InlineData(0, 0)]
    public void FloorTo_WhenOneMinute_ShouldRoundTowardNegativeInfinity(int seconds, int expectedSeconds)
    {
        // Arrange
        TimeSpan value = TimeSpan.FromSeconds(seconds);

        // Act
        TimeSpan result = value.FloorTo(1.Minutes());

        // Assert
        result.Should().Be(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public void FloorTo_WhenIntervalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().FloorTo(TimeSpan.Zero);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("interval");
    }

    [Theory]
    [InlineData(100, 120)]
    [InlineData(61, 120)]
    [InlineData(120, 120)]
    [InlineData(-100, -60)]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    public void CeilingTo_WhenOneMinute_ShouldRoundTowardPositiveInfinity(int seconds, int expectedSeconds)
    {
        // Arrange
        TimeSpan value = TimeSpan.FromSeconds(seconds);

        // Act
        TimeSpan result = value.CeilingTo(1.Minutes());

        // Assert
        result.Should().Be(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public void CeilingTo_WhenIntervalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().CeilingTo(-1.Seconds());

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("interval");
    }

    [Fact]
    public void CeilingToAndFloorTo_WhenValueIsExtremeAndResultIsTowardZero_ShouldNotOverflow()
    {
        // Act
        TimeSpan ceiling = TimeSpan.MinValue.CeilingTo(1.Hours());
        TimeSpan floor = TimeSpan.MaxValue.FloorTo(1.Hours());

        // Assert
        ceiling.Ticks.Should().Be(TimeSpan.MinValue.Ticks - (TimeSpan.MinValue.Ticks % TimeSpan.TicksPerHour));
        floor.Ticks.Should().Be(TimeSpan.MaxValue.Ticks - (TimeSpan.MaxValue.Ticks % TimeSpan.TicksPerHour));
    }

    [Fact]
    public void FloorToAndCeilingTo_WhenResultWouldLeaveTheRange_ShouldThrowOverflowException()
    {
        // Act
        Action floorBelowMin = () => TimeSpan.MinValue.FloorTo(1.Hours());
        Action ceilingAboveMax = () => TimeSpan.MaxValue.CeilingTo(1.Hours());

        // Assert
        floorBelowMin.Should().Throw<OverflowException>();
        ceilingAboveMax.Should().Throw<OverflowException>();
    }
}
