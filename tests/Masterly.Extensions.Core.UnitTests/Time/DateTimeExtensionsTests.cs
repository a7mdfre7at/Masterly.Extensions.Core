using System;
using System.Collections.Generic;
using System.Linq;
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

    [Fact]
    public void To_WhenEndIsLater_ShouldYieldEveryDayIncludingBothEnds()
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, 1);

        // Act
        List<DateTime> result = start.To(new DateTime(2024, 5, 3)).ToList();

        // Assert
        result.Should().Equal(new DateTime(2024, 5, 1), new DateTime(2024, 5, 2), new DateTime(2024, 5, 3));
    }

    [Fact]
    public void To_WhenEndIsSameMoment_ShouldYieldOneItem()
    {
        // Act
        IEnumerable<DateTime> result = Reference.To(Reference);

        // Assert
        result.Should().Equal(Reference);
    }

    [Fact]
    public void To_WhenEndIsBeforeStart_ShouldYieldNothing()
    {
        // Act
        IEnumerable<DateTime> result = Reference.To(Reference.AddDays(-1));

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void To_WhenCrossingLeapDay_ShouldYieldConsecutiveDays()
    {
        // Act
        List<DateTime> result = new DateTime(2024, 2, 28).To(new DateTime(2024, 3, 1)).ToList();

        // Assert
        result.Should().Equal(new DateTime(2024, 2, 28), new DateTime(2024, 2, 29), new DateTime(2024, 3, 1));
    }

    [Fact]
    public void To_WhenStartHasKind_ShouldKeepTheKind()
    {
        // Act
        List<DateTime> result = Reference.To(Reference.AddDays(1)).ToList();

        // Assert
        result.Should().HaveCount(2).And.OnlyContain(moment => moment.Kind == DateTimeKind.Utc);
    }

    [Fact]
    public void ToWithStep_WhenThirtyMinuteStepsOverTwoHours_ShouldYieldFiveMoments()
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, 15, 0, 0, 0);

        // Act
        List<DateTime> result = start.To(start.AddHours(2), TimeSpan.FromMinutes(30)).ToList();

        // Assert
        result.Should().Equal(
            start,
            start.AddMinutes(30),
            start.AddMinutes(60),
            start.AddMinutes(90),
            start.AddMinutes(120));
    }

    [Fact]
    public void ToWithStep_WhenStepDoesNotLandOnEnd_ShouldStopBeforeEnd()
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, 15, 0, 0, 0);

        // Act
        List<DateTime> result = start.To(start.AddHours(1), TimeSpan.FromMinutes(25)).ToList();

        // Assert
        result.Should().Equal(start, start.AddMinutes(25), start.AddMinutes(50));
    }

    [Fact]
    public void ToWithStep_WhenEndIsBeforeStart_ShouldYieldNothing()
    {
        // Act
        IEnumerable<DateTime> result = Reference.To(Reference.AddMinutes(-1), TimeSpan.FromMinutes(1));

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToWithStep_WhenStepIsNotPositive_ShouldThrowArgumentOutOfRangeException(int stepMinutes)
    {
        // Act
        Action act = () => Reference.To(Reference.AddHours(1), TimeSpan.FromMinutes(stepMinutes));

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("step");
    }

    [Fact]
    public void ToWithStep_WhenReachingDateTimeMaxValue_ShouldStopWithoutOverflowing()
    {
        // Arrange
        DateTime start = DateTime.MaxValue.AddDays(-2);

        // Act
        List<DateTime> result = start.To(DateTime.MaxValue, TimeSpan.FromDays(1)).ToList();

        // Assert
        result.Should().Equal(start, start.AddDays(1), DateTime.MaxValue);
    }

    [Fact]
    public void To_WhenNextDayWouldPassDateTimeMaxValue_ShouldStopWithoutOverflowing()
    {
        // Arrange
        DateTime lastDay = DateTime.MaxValue.Date;

        // Act
        List<DateTime> result = lastDay.To(DateTime.MaxValue).ToList();

        // Assert
        result.Should().Equal(lastDay);
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(3, 31, 1)]
    [InlineData(4, 1, 2)]
    [InlineData(6, 30, 2)]
    [InlineData(7, 1, 3)]
    [InlineData(9, 30, 3)]
    [InlineData(10, 1, 4)]
    [InlineData(12, 31, 4)]
    public void Quarter_WhenCalled_ShouldReturnTheCalendarQuarter(int month, int day, int expected)
    {
        // Arrange
        DateTime date = new DateTime(2026, month, day);

        // Act
        int result = date.Quarter();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(2026, 11, 4, 45)]
    [InlineData(2027, 1, 1, 53)]
    [InlineData(2026, 1, 1, 1)]
    [InlineData(2024, 12, 30, 1)]
    [InlineData(2026, 12, 31, 53)]
    [InlineData(2021, 1, 3, 53)]
    [InlineData(2021, 1, 4, 1)]
    public void WeekOfYear_WhenCalled_ShouldReturnTheIsoWeekNumber(int year, int month, int day, int expected)
    {
        // Arrange
        DateTime date = new DateTime(year, month, day);

        // Act
        int result = date.WeekOfYear();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(DayOfWeek.Thursday, 16)]
    [InlineData(DayOfWeek.Friday, 17)]
    [InlineData(DayOfWeek.Sunday, 19)]
    [InlineData(DayOfWeek.Monday, 20)]
    [InlineData(DayOfWeek.Tuesday, 21)]
    [InlineData(DayOfWeek.Wednesday, 22)]
    public void Next_WhenCalled_ShouldReturnTheNextSuchDayStrictlyAfterTheDate(DayOfWeek dayOfWeek, int expectedDay)
    {
        // Act
        DateTime result = Wednesday.Next(dayOfWeek);

        // Assert
        result.Should().Be(new DateTime(2024, 5, expectedDay, 14, 30, 15, DateTimeKind.Utc));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(DayOfWeek.Tuesday, 14)]
    [InlineData(DayOfWeek.Monday, 13)]
    [InlineData(DayOfWeek.Sunday, 12)]
    [InlineData(DayOfWeek.Friday, 10)]
    [InlineData(DayOfWeek.Thursday, 9)]
    [InlineData(DayOfWeek.Wednesday, 8)]
    public void Previous_WhenCalled_ShouldReturnThePreviousSuchDayStrictlyBeforeTheDate(
        DayOfWeek dayOfWeek,
        int expectedDay)
    {
        // Act
        DateTime result = Wednesday.Previous(dayOfWeek);

        // Assert
        result.Should().Be(new DateTime(2024, 5, expectedDay, 14, 30, 15, DateTimeKind.Utc));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Next_WhenCrossingAMonthBoundary_ShouldRollIntoTheNextMonth()
    {
        // Arrange
        DateTime friday = new DateTime(2024, 5, 31);

        // Act
        DateTime result = friday.Next(DayOfWeek.Monday);

        // Assert
        result.Should().Be(new DateTime(2024, 6, 3));
    }

    [Fact]
    public void Previous_WhenCrossingAYearBoundary_ShouldRollIntoThePreviousYear()
    {
        // Arrange
        DateTime monday = new DateTime(2024, 1, 1);

        // Act
        DateTime result = monday.Previous(DayOfWeek.Friday);

        // Assert
        result.Should().Be(new DateTime(2023, 12, 29));
    }

    [Fact]
    public void To_WhenStartHasATimeOfDayAndEndIsMidnight_ShouldStopBeforeTheEndDate()
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, 1, 14, 30, 0);
        DateTime end = new DateTime(2024, 5, 3);

        // Act
        List<DateTime> result = start.To(end).ToList();

        // Assert
        result.Should().Equal(new DateTime(2024, 5, 1, 14, 30, 0), new DateTime(2024, 5, 2, 14, 30, 0));
    }

    [Fact]
    public void To_WhenBothEndsAreDates_ShouldIncludeBothEnds()
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, 1, 14, 30, 0);
        DateTime end = new DateTime(2024, 5, 3, 9, 0, 0);

        // Act
        List<DateTime> result = start.Date.To(end.Date).ToList();

        // Assert
        result.Should().Equal(new DateTime(2024, 5, 1), new DateTime(2024, 5, 2), new DateTime(2024, 5, 3));
    }
}
