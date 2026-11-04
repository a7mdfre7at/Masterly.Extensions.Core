using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Time;

public sealed class DateTimeCalendarTests
{
    // 2024-05-15 is a Wednesday; 2024-05-01 is also a Wednesday.
    private static readonly DateTime Wednesday = new DateTime(2024, 5, 15, 14, 30, 15, DateTimeKind.Utc);

    private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(2, 10, 1)]
    [InlineData(5, 15, 4)]
    [InlineData(9, 30, 7)]
    [InlineData(12, 31, 10)]
    public void StartOfQuarter_WhenCalled_ShouldReturnFirstDayOfQuarterAtMidnight(int month, int day, int expectedMonth)
    {
        // Arrange
        DateTime date = new DateTime(2024, month, day, 14, 30, 0, DateTimeKind.Utc);

        // Act
        DateTime result = date.StartOfQuarter();

        // Assert
        result.Should().Be(new DateTime(2024, expectedMonth, 1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(2, 10, 4)]
    [InlineData(5, 15, 7)]
    [InlineData(9, 30, 10)]
    public void EndOfQuarter_WhenCalled_ShouldReturnLastTickOfQuarter(int month, int day, int nextQuarterMonth)
    {
        // Arrange
        DateTime date = new DateTime(2024, month, day, 14, 30, 0, DateTimeKind.Utc);

        // Act
        DateTime result = date.EndOfQuarter();

        // Assert
        result.Should().Be(new DateTime(2024, nextQuarterMonth, 1).AddTicks(-1));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EndOfQuarter_WhenFourthQuarter_ShouldReturnLastTickOfYear()
    {
        // Arrange
        DateTime date = new DateTime(2024, 11, 2);

        // Act
        DateTime result = date.EndOfQuarter();

        // Assert
        result.Should().Be(new DateTime(2025, 1, 1).AddTicks(-1));
    }

    [Fact]
    public void IsSameDay_WhenSameDateWithDifferentTimesAndKinds_ShouldReturnTrue()
    {
        // Arrange
        DateTime morning = new DateTime(2024, 5, 15, 0, 0, 0, DateTimeKind.Local);
        DateTime night = new DateTime(2024, 5, 15, 23, 59, 59, DateTimeKind.Utc);

        // Act
        bool result = morning.IsSameDay(night);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsSameDay_WhenOneTickApartAcrossMidnight_ShouldReturnFalse()
    {
        // Arrange
        DateTime lastTick = new DateTime(2024, 5, 16).AddTicks(-1);
        DateTime midnight = new DateTime(2024, 5, 16);

        // Act
        bool result = lastTick.IsSameDay(midnight);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsSameMonth_WhenFirstAndLastDayOfMonth_ShouldReturnTrue()
    {
        // Act
        bool result = new DateTime(2024, 5, 1).IsSameMonth(new DateTime(2024, 5, 31, 23, 0, 0));

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsSameMonth_WhenSameMonthOfDifferentYears_ShouldReturnFalse()
    {
        // Act
        bool result = new DateTime(2024, 5, 15).IsSameMonth(new DateTime(2023, 5, 15));

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsSameWeek_WhenMondayAndFollowingSunday_ShouldReturnTrue()
    {
        // Arrange
        DateTime monday = new DateTime(2024, 5, 13);
        DateTime sunday = new DateTime(2024, 5, 19, 23, 0, 0);

        // Act
        bool result = monday.IsSameWeek(sunday);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsSameWeek_WhenSundayAndFollowingMonday_ShouldReturnFalse()
    {
        // Arrange
        DateTime sunday = new DateTime(2024, 5, 19);
        DateTime monday = new DateTime(2024, 5, 20);

        // Act
        bool result = sunday.IsSameWeek(monday);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsSameWeek_WhenWeekStartsSunday_ShouldGroupSundayWithFollowingMonday()
    {
        // Arrange
        DateTime saturday = new DateTime(2024, 5, 18);
        DateTime sunday = new DateTime(2024, 5, 19);
        DateTime monday = new DateTime(2024, 5, 20);

        // Act
        bool sundayAndMonday = sunday.IsSameWeek(monday, DayOfWeek.Sunday);
        bool saturdayAndSunday = saturday.IsSameWeek(sunday, DayOfWeek.Sunday);

        // Assert
        sundayAndMonday.Should().BeTrue();
        saturdayAndSunday.Should().BeFalse();
    }

    [Fact]
    public void BusinessDaysUntil_WhenSameDay_ShouldReturnZero()
    {
        // Act
        int result = Wednesday.BusinessDaysUntil(Wednesday.AddHours(5));

        // Assert
        result.Should().Be(0);
    }

    [Theory]
    [InlineData(17, 20, 1)]
    [InlineData(17, 18, 0)]
    [InlineData(17, 19, 0)]
    [InlineData(13, 17, 4)]
    [InlineData(13, 20, 5)]
    [InlineData(18, 20, 1)]
    [InlineData(18, 19, 0)]
    [InlineData(19, 20, 1)]
    [InlineData(13, 31, 14)]
    public void BusinessDaysUntil_WhenEndIsLater_ShouldCountWeekdaysAfterStartUpToEnd(
        int startDay,
        int endDay,
        int expected)
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, startDay);
        DateTime end = new DateTime(2024, 5, endDay);

        // Act
        int result = start.BusinessDaysUntil(end);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(20, 17, -1)]
    [InlineData(20, 13, -5)]
    [InlineData(20, 18, -1)]
    [InlineData(19, 17, 0)]
    [InlineData(18, 17, 0)]
    [InlineData(19, 18, 0)]
    public void BusinessDaysUntil_WhenEndIsEarlier_ShouldNegateTheReverseCount(int startDay, int endDay, int expected)
    {
        // Arrange
        DateTime start = new DateTime(2024, 5, startDay);
        DateTime end = new DateTime(2024, 5, endDay);

        // Act
        int result = start.BusinessDaysUntil(end);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void BusinessDaysUntil_WhenWholeYear_ShouldUseFullWeekArithmetic()
    {
        // Arrange
        DateTime newYear = new DateTime(2024, 1, 1);
        DateTime newYearsEve = new DateTime(2024, 12, 31);

        // Act
        int result = newYear.BusinessDaysUntil(newYearsEve);

        // Assert: 2024 has 262 weekdays, minus the Monday it starts on.
        result.Should().Be(261);
    }

    [Fact]
    public void BusinessDaysUntil_WhenTimesOfDayDiffer_ShouldCompareDatesOnly()
    {
        // Arrange
        DateTime lateTuesday = new DateTime(2024, 5, 14, 23, 0, 0);
        DateTime earlyWednesday = new DateTime(2024, 5, 15, 1, 0, 0);

        // Act
        int result = lateTuesday.BusinessDaysUntil(earlyWednesday);

        // Assert
        result.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(23)]
    [InlineData(100)]
    [InlineData(-1)]
    [InlineData(-5)]
    [InlineData(-47)]
    public void BusinessDaysUntil_WhenEndComesFromAddBusinessDays_ShouldRoundTrip(int days)
    {
        // Arrange
        DateTime end = Wednesday.AddBusinessDays(days);

        // Act
        int result = Wednesday.BusinessDaysUntil(end);

        // Assert
        result.Should().Be(days);
    }

    [Fact]
    public void ToUnixTimeSeconds_WhenUtc_ShouldMatchDateTimeOffset()
    {
        // Arrange
        DateTime noon = new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Utc);

        // Act
        long result = noon.ToUnixTimeSeconds();

        // Assert
        result.Should().Be(1715774400L);
        result.Should().Be(new DateTimeOffset(noon).ToUnixTimeSeconds());
    }

    [Fact]
    public void ToUnixTimeSeconds_WhenEpoch_ShouldReturnZero()
    {
        // Act
        long result = UnixEpoch.ToUnixTimeSeconds();

        // Assert
        result.Should().Be(0L);
    }

    [Fact]
    public void ToUnixTimeSeconds_WhenBeforeEpoch_ShouldReturnNegativeAndDropFractions()
    {
        // Arrange
        DateTime halfSecondBefore = UnixEpoch.AddMilliseconds(-500);

        // Act
        long result = halfSecondBefore.ToUnixTimeSeconds();

        // Assert
        result.Should().Be(-1L);
        result.Should().Be(new DateTimeOffset(halfSecondBefore).ToUnixTimeSeconds());
    }

    [Fact]
    public void ToUnixTimeSeconds_WhenUnspecified_ShouldTreatValueAsUtc()
    {
        // Arrange
        DateTime unspecified = new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Unspecified);

        // Act
        long result = unspecified.ToUnixTimeSeconds();

        // Assert
        result.Should().Be(1715774400L);
    }

    [Fact]
    public void ToUnixTimeSeconds_WhenLocal_ShouldConvertToUtcFirst()
    {
        // Arrange
        DateTime local = new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Local);

        // Act
        long result = local.ToUnixTimeSeconds();

        // Assert
        result.Should().Be(new DateTimeOffset(local).ToUnixTimeSeconds());
    }

    [Fact]
    public void ToUnixTimeMilliseconds_WhenUtc_ShouldIncludeMillisecondsAndDropTicks()
    {
        // Arrange
        DateTime moment = new DateTime(2024, 5, 15, 12, 0, 0, 250, DateTimeKind.Utc).AddTicks(9999);

        // Act
        long result = moment.ToUnixTimeMilliseconds();

        // Assert
        result.Should().Be(1715774400250L);
    }

    [Fact]
    public void ToUnixTimeMilliseconds_WhenLocal_ShouldMatchDateTimeOffset()
    {
        // Arrange
        DateTime local = new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Local);

        // Act
        long result = local.ToUnixTimeMilliseconds();

        // Assert
        result.Should().Be(new DateTimeOffset(local).ToUnixTimeMilliseconds());
    }

    [Fact]
    public void FromUnixTimeSeconds_WhenCalled_ShouldReturnUtcDateTime()
    {
        // Act
        DateTime result = 1715774400L.FromUnixTimeSeconds();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 15, 12, 0, 0));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(-62135596800L)]
    [InlineData(253402300799L)]
    public void FromUnixTimeSeconds_WhenInRange_ShouldMatchDateTimeOffset(long seconds)
    {
        // Act
        DateTime result = seconds.FromUnixTimeSeconds();

        // Assert
        result.Should().Be(DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime);
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(-62135596801L)]
    [InlineData(253402300800L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void FromUnixTimeSeconds_WhenOutOfRange_ShouldThrowArgumentOutOfRangeException(long seconds)
    {
        // Act
        Action act = () => seconds.FromUnixTimeSeconds();

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("seconds");
    }

    [Fact]
    public void FromUnixTimeSeconds_WhenRoundTripping_ShouldReturnOriginalSecond()
    {
        // Arrange
        DateTime original = new DateTime(2024, 5, 15, 12, 34, 56, DateTimeKind.Utc);

        // Act
        DateTime result = original.ToUnixTimeSeconds().FromUnixTimeSeconds();

        // Assert
        result.Should().Be(original);
    }

    [Fact]
    public void FromUnixTimeMilliseconds_WhenCalled_ShouldReturnUtcDateTime()
    {
        // Act
        DateTime result = 1715774400250L.FromUnixTimeMilliseconds();

        // Assert
        result.Should().Be(new DateTime(2024, 5, 15, 12, 0, 0, 250));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(-62135596800001L)]
    [InlineData(253402300800000L)]
    [InlineData(long.MaxValue)]
    public void FromUnixTimeMilliseconds_WhenOutOfRange_ShouldThrowArgumentOutOfRangeException(long milliseconds)
    {
        // Act
        Action act = () => milliseconds.FromUnixTimeMilliseconds();

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("milliseconds");
    }

    [Fact]
    public void FromUnixTimeMilliseconds_WhenRoundTripping_ShouldReturnOriginalMillisecond()
    {
        // Arrange
        DateTime original = new DateTime(2024, 5, 15, 12, 34, 56, 789, DateTimeKind.Utc);

        // Act
        DateTime result = original.ToUnixTimeMilliseconds().FromUnixTimeMilliseconds();

        // Assert
        result.Should().Be(original);
    }

    [Theory]
    [InlineData(DayOfWeek.Wednesday, 1, 1)]
    [InlineData(DayOfWeek.Tuesday, 2, 14)]
    [InlineData(DayOfWeek.Monday, 1, 6)]
    [InlineData(DayOfWeek.Wednesday, 5, 29)]
    [InlineData(DayOfWeek.Friday, 5, 31)]
    [InlineData(DayOfWeek.Sunday, 4, 26)]
    public void NthWeekdayOfMonth_WhenOccurrenceExists_ShouldReturnThatDayAtMidnight(
        DayOfWeek dayOfWeek,
        int occurrence,
        int expectedDay)
    {
        // Act
        DateTime? result = Wednesday.NthWeekdayOfMonth(dayOfWeek, occurrence);

        // Assert
        result.Should().Be(new DateTime(2024, 5, expectedDay));
        result!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(DayOfWeek.Saturday)]
    [InlineData(DayOfWeek.Sunday)]
    [InlineData(DayOfWeek.Monday)]
    [InlineData(DayOfWeek.Tuesday)]
    public void NthWeekdayOfMonth_WhenFifthOccurrenceDoesNotExist_ShouldReturnNull(DayOfWeek dayOfWeek)
    {
        // Act
        DateTime? result = Wednesday.NthWeekdayOfMonth(dayOfWeek, 5);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void NthWeekdayOfMonth_WhenFebruaryStartsOnTheWeekday_ShouldFindFourOccurrences()
    {
        // Arrange: February 2021 has exactly 28 days and starts on a Monday.
        DateTime february = new DateTime(2021, 2, 20);

        // Act
        DateTime? fourth = february.NthWeekdayOfMonth(DayOfWeek.Monday, 4);
        DateTime? fifth = february.NthWeekdayOfMonth(DayOfWeek.Monday, 5);

        // Assert
        fourth.Should().Be(new DateTime(2021, 2, 22));
        fifth.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void NthWeekdayOfMonth_WhenOccurrenceIsOutOfRange_ShouldThrowArgumentOutOfRangeException(int occurrence)
    {
        // Act
        Action act = () => Wednesday.NthWeekdayOfMonth(DayOfWeek.Monday, occurrence);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("occurrence");
    }

    [Theory]
    [InlineData(DayOfWeek.Friday, 31)]
    [InlineData(DayOfWeek.Saturday, 25)]
    [InlineData(DayOfWeek.Wednesday, 29)]
    [InlineData(DayOfWeek.Thursday, 30)]
    public void LastWeekdayOfMonth_WhenCalled_ShouldReturnLastOccurrenceAtMidnight(DayOfWeek dayOfWeek, int expectedDay)
    {
        // Act
        DateTime result = Wednesday.LastWeekdayOfMonth(dayOfWeek);

        // Assert
        result.Should().Be(new DateTime(2024, 5, expectedDay));
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void LastWeekdayOfMonth_WhenLeapDayIsThatWeekday_ShouldReturnLeapDay()
    {
        // Arrange: 2024-02-29 is a Thursday.
        DateTime february = new DateTime(2024, 2, 3);

        // Act
        DateTime thursday = february.LastWeekdayOfMonth(DayOfWeek.Thursday);
        DateTime friday = february.LastWeekdayOfMonth(DayOfWeek.Friday);

        // Assert
        thursday.Should().Be(new DateTime(2024, 2, 29));
        friday.Should().Be(new DateTime(2024, 2, 23));
    }
}
