using System;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Time;

public sealed class DateTimeRoundingTests
{
    [Theory]
    [InlineData(10, 7, 0, 10, 0)]
    [InlineData(10, 8, 0, 10, 15)]
    [InlineData(10, 7, 30, 10, 15)]
    [InlineData(10, 7, 29, 10, 0)]
    [InlineData(10, 0, 0, 10, 0)]
    [InlineData(10, 22, 30, 10, 30)]
    [InlineData(10, 52, 30, 11, 0)]
    public void RoundTo_WhenFifteenMinutes_ShouldRoundToNearestAndMidpointUp(
        int hour,
        int minute,
        int second,
        int expectedHour,
        int expectedMinute)
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, hour, minute, second);

        // Act
        DateTime result = value.RoundTo(15.Minutes());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, 15, expectedHour, expectedMinute, 0));
    }

    [Fact]
    public void RoundTo_WhenCrossingMidnight_ShouldMoveToNextDay()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 23, 53, 0);

        // Act
        DateTime result = value.RoundTo(15.Minutes());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, 16, 0, 0, 0));
    }

    [Theory]
    [InlineData(10, 29, 59, 10)]
    [InlineData(10, 30, 0, 11)]
    public void RoundTo_WhenOneHour_ShouldAlignWithClockHours(int hour, int minute, int second, int expectedHour)
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, hour, minute, second);

        // Act
        DateTime result = value.RoundTo(1.Hours());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, 15, expectedHour, 0, 0));
    }

    [Theory]
    [InlineData(11, 59, 15)]
    [InlineData(12, 0, 16)]
    public void RoundTo_WhenOneDay_ShouldAlignWithCalendarDays(int hour, int minute, int expectedDay)
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, hour, minute, 0);

        // Act
        DateTime result = value.RoundTo(1.Days());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, expectedDay));
    }

    [Fact]
    public void RoundTo_WhenIntervalIsOneTick_ShouldReturnSameValue()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 7, 3).AddTicks(1234567);

        // Act
        DateTime result = value.RoundTo(TimeSpan.FromTicks(1));

        // Assert
        result.ShouldBe(value);
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void RoundTo_WhenCalled_ShouldKeepKind(DateTimeKind kind)
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 8, 0, kind);

        // Act
        DateTime result = value.RoundTo(15.Minutes());

        // Assert
        result.Kind.ShouldBe(kind);
        result.Minute.ShouldBe(15);
    }

    [Fact]
    public void RoundTo_WhenIntervalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 8, 0);

        // Act
        Action act = () => value.RoundTo(TimeSpan.Zero);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Fact]
    public void RoundTo_WhenIntervalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 8, 0);

        // Act
        Action act = () => value.RoundTo(-5.Minutes());

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Theory]
    [InlineData(10, 8, 10, 0)]
    [InlineData(10, 14, 10, 0)]
    [InlineData(10, 15, 10, 15)]
    [InlineData(10, 59, 10, 45)]
    public void FloorTo_WhenFifteenMinutes_ShouldRoundDown(int hour, int minute, int expectedHour, int expectedMinute)
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, hour, minute, 59);

        // Act
        DateTime result = value.FloorTo(15.Minutes());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, 15, expectedHour, expectedMinute, 0));
    }

    [Fact]
    public void FloorTo_WhenSevenDays_ShouldAlignWithMondayWeeksBecauseMinValueIsAMonday()
    {
        // Arrange
        DateTime wednesday = new DateTime(2024, 5, 15, 14, 30, 0);

        // Act
        DateTime result = wednesday.FloorTo(7.Days());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, 13));
        result.DayOfWeek.ShouldBe(DayOfWeek.Monday);
    }

    [Fact]
    public void FloorTo_WhenCalled_ShouldKeepKind()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 8, 0, DateTimeKind.Utc);

        // Act
        DateTime result = value.FloorTo(1.Hours());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, 15, 10, 0, 0, DateTimeKind.Utc));
        result.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void FloorTo_WhenIntervalIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 8, 0);

        // Act
        Action act = () => value.FloorTo(TimeSpan.Zero);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Theory]
    [InlineData(10, 1, 10, 15)]
    [InlineData(10, 14, 10, 15)]
    [InlineData(10, 16, 10, 30)]
    [InlineData(10, 46, 11, 0)]
    public void CeilingTo_WhenFifteenMinutes_ShouldRoundUp(int hour, int minute, int expectedHour, int expectedMinute)
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, hour, minute, 0);

        // Act
        DateTime result = value.CeilingTo(15.Minutes());

        // Assert
        result.ShouldBe(new DateTime(2024, 5, 15, expectedHour, expectedMinute, 0));
    }

    [Fact]
    public void CeilingTo_WhenAlreadyOnBoundary_ShouldReturnSameValue()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 15, 0, DateTimeKind.Utc);

        // Act
        DateTime result = value.CeilingTo(15.Minutes());

        // Assert
        result.ShouldBe(value);
        result.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void CeilingTo_WhenResultWouldPassMaxValue_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => DateTime.MaxValue.CeilingTo(1.Hours());

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void CeilingTo_WhenIntervalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15, 10, 8, 0);

        // Act
        Action act = () => value.CeilingTo(-1.Hours());

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }
}
