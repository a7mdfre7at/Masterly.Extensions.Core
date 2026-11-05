using System;
using Shouldly;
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
        result.ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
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
        smallResult.ShouldBe(TimeSpan.Zero);
        largeResult.ShouldBe(1.Hours());
    }

    [Fact]
    public void RoundTo_WhenIntervalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().RoundTo(TimeSpan.Zero);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Fact]
    public void RoundTo_WhenIntervalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().RoundTo(-1.Minutes());

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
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
        result.ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public void FloorTo_WhenIntervalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().FloorTo(TimeSpan.Zero);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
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
        result.ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public void CeilingTo_WhenIntervalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => 90.Seconds().CeilingTo(-1.Seconds());

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Fact]
    public void CeilingToAndFloorTo_WhenValueIsExtremeAndResultIsTowardZero_ShouldNotOverflow()
    {
        // Act
        TimeSpan ceiling = TimeSpan.MinValue.CeilingTo(1.Hours());
        TimeSpan floor = TimeSpan.MaxValue.FloorTo(1.Hours());

        // Assert
        ceiling.Ticks.ShouldBe(TimeSpan.MinValue.Ticks - (TimeSpan.MinValue.Ticks % TimeSpan.TicksPerHour));
        floor.Ticks.ShouldBe(TimeSpan.MaxValue.Ticks - (TimeSpan.MaxValue.Ticks % TimeSpan.TicksPerHour));
    }

    [Fact]
    public void FloorToAndCeilingTo_WhenResultWouldLeaveTheRange_ShouldThrowOverflowException()
    {
        // Act
        Action floorBelowMin = () => TimeSpan.MinValue.FloorTo(1.Hours());
        Action ceilingAboveMax = () => TimeSpan.MaxValue.CeilingTo(1.Hours());

        // Assert
        Should.Throw<OverflowException>(floorBelowMin);
        Should.Throw<OverflowException>(ceilingAboveMax);
    }
}
