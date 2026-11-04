using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Time;

public sealed class DateTimeExtensionsTests
{
    // 2024-05-15 is a Wednesday.
    private static readonly DateTime Wednesday = new DateTime(2024, 5, 15, 14, 30, 15, DateTimeKind.Utc);

    private static readonly DateTime Reference = new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void StartOfDay_WhenCalled_ShouldReturnMidnightAndKeepKind()
    {
        // Act
        DateTime result = Wednesday.StartOfDay();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 15, 0, 0, 0, DateTimeKind.Utc));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EndOfDay_WhenCalled_ShouldReturnLastTickOfDay()
    {
        // Act
        DateTime result = Wednesday.EndOfDay();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 16, 0, 0, 0, DateTimeKind.Utc).AddTicks(-1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void StartOfWeek_WhenUsingDefault_ShouldReturnMonday()
    {
        // Act
        DateTime result = Wednesday.StartOfWeek();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 13));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void StartOfWeek_WhenDateIsSundayAndWeekStartsMonday_ShouldReturnPreviousMonday()
    {
        // Arrange
        DateTime sunday = new DateTime(2024, 5, 19, 8, 0, 0);

        // Act
        DateTime result = sunday.StartOfWeek();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 13));
    }

    [Fact]
    public void StartOfWeek_WhenWeekStartsSunday_ShouldReturnSunday()
    {
        // Act
        DateTime result = Wednesday.StartOfWeek(DayOfWeek.Sunday);

        // Assert
        result.Should().Be(new DateTime(2024, 5, 12));
    }

    [Fact]
    public void EndOfWeek_WhenUsingDefault_ShouldReturnEndOfSunday()
    {
        // Act
        DateTime result = Wednesday.EndOfWeek();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 20).AddTicks(-1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EndOfWeek_WhenWeekStartsSunday_ShouldReturnEndOfSaturday()
    {
        // Act
        DateTime result = Wednesday.EndOfWeek(DayOfWeek.Sunday);

        // Assert
        result.Should().Be(new DateTime(2024, 5, 19).AddTicks(-1));
    }

    [Fact]
    public void StartOfMonth_WhenCalled_ShouldReturnFirstDayAtMidnightAndKeepKind()
    {
        // Act
        DateTime result = Wednesday.StartOfMonth();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EndOfMonth_WhenMonthHas31Days_ShouldReturnLastTickOf31st()
    {
        // Act
        DateTime result = Wednesday.EndOfMonth();

        // Assert
        result.Should().Be(new DateTime(2024, 6, 1).AddTicks(-1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EndOfMonth_WhenFebruaryInLeapYear_ShouldReturnEndOf29th()
    {
        // Arrange
        DateTime date = new DateTime(2024, 2, 10);

        // Act
        DateTime result = date.EndOfMonth();

        // Assert
        result.Should().Be(new DateTime(2024, 2, 29, 23, 59, 59).AddTicks(TimeSpan.TicksPerSecond - 1));
    }

    [Fact]
    public void EndOfMonth_WhenFebruaryInCommonYear_ShouldReturnEndOf28th()
    {
        // Arrange
        DateTime date = new DateTime(2023, 2, 10);

        // Act
        DateTime result = date.EndOfMonth();

        // Assert
        result.Should().Be(new DateTime(2023, 3, 1).AddTicks(-1));
    }

    [Fact]
    public void StartOfYear_WhenCalled_ShouldReturnJanuaryFirstAndKeepKind()
    {
        // Act
        DateTime result = Wednesday.StartOfYear();

        // Assert
        result.Should().Be(new DateTime(2024, 1, 1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EndOfYear_WhenCalled_ShouldReturnLastTickOfDecember31st()
    {
        // Act
        DateTime result = Wednesday.EndOfYear();

        // Assert
        result.Should().Be(new DateTime(2025, 1, 1).AddTicks(-1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(2024, 5, 18, true)]
    [InlineData(2024, 5, 19, true)]
    [InlineData(2024, 5, 17, false)]
    [InlineData(2024, 5, 20, false)]
    public void IsWeekend_WhenCalled_ShouldBeTrueOnlyOnSaturdayAndSunday(int year, int month, int day, bool expected)
    {
        // Arrange
        DateTime date = new DateTime(year, month, day);

        // Act
        bool result = date.IsWeekend();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(17, 1, 20)]
    [InlineData(18, 5, 24)]
    [InlineData(20, -1, 17)]
    [InlineData(15, 0, 15)]
    [InlineData(18, 0, 18)]
    [InlineData(15, 5, 22)]
    [InlineData(15, -10, 1)]
    public void AddBusinessDays_WhenCalled_ShouldSkipWeekends(int startDay, int days, int expectedDay)
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, startDay, 9, 30, 0);

        // Act
        DateTime result = start.AddBusinessDays(days);

        // Assert
        result.Should().Be(new DateTime(2024, 5, expectedDay, 9, 30, 0));
    }

    [Theory]
    [InlineData(2024, 6, 14, 23)]
    [InlineData(2024, 6, 15, 24)]
    [InlineData(2024, 12, 31, 24)]
    [InlineData(2000, 6, 15, 0)]
    public void Age_WhenCalled_ShouldCountCompletedYears(int year, int month, int day, int expected)
    {
        // Arrange
        DateTime birthDate = new DateTime(2000, 6, 15);

        // Act
        int result = birthDate.Age(new DateTime(year, month, day));

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(2023, 2, 27, 22)]
    [InlineData(2023, 2, 28, 23)]
    [InlineData(2024, 2, 28, 23)]
    [InlineData(2024, 2, 29, 24)]
    public void Age_WhenBornOnFebruary29_ShouldCountBirthdayOnFebruary28InCommonYears(
        int year,
        int month,
        int day,
        int expected)
    {
        // Arrange
        DateTime birthDate = new DateTime(2000, 2, 29);

        // Act
        int result = birthDate.Age(new DateTime(year, month, day));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Age_WhenReferenceIsBeforeBirth_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        DateTime birthDate = new DateTime(2000, 6, 15);

        // Act
        Action act = () => birthDate.Age(new DateTime(2000, 6, 14));

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("today");
    }

    [Theory]
    [InlineData(-10, "just now")]
    [InlineData(10, "just now")]
    [InlineData(-44, "just now")]
    [InlineData(-45, "a minute ago")]
    [InlineData(-60, "a minute ago")]
    [InlineData(-300, "5 minutes ago")]
    [InlineData(-3_600, "an hour ago")]
    [InlineData(-10_800, "3 hours ago")]
    [InlineData(-86_400, "yesterday")]
    [InlineData(86_400, "tomorrow")]
    [InlineData(-259_200, "3 days ago")]
    [InlineData(259_200, "in 3 days")]
    [InlineData(-2_592_000, "a month ago")]
    [InlineData(-5_270_400, "2 months ago")]
    [InlineData(-31_536_000, "a year ago")]
    [InlineData(-63_072_000, "2 years ago")]
    [InlineData(300, "in 5 minutes")]
    public void ToRelativeTime_WhenComparedWithReference_ShouldDescribeDistance(int offsetSeconds, string expected)
    {
        // Arrange
        DateTime value = Reference.AddSeconds(offsetSeconds);

        // Act
        string result = value.ToRelativeTime(Reference);

        // Assert
        result.Should().Be(expected);
    }
}
