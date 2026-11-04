using System;
using System.Globalization;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Time;

public sealed class TimeSpanExtensionsTests
{
    private static readonly DateTime Moment = new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DateTimeOffset OffsetMoment =
        new DateTimeOffset(2024, 5, 15, 12, 0, 0, TimeSpan.FromHours(3));

    [Fact]
    public void Milliseconds_WhenCalledOnInt_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 250.Milliseconds();

        // Assert
        result.Should().Be(TimeSpan.FromMilliseconds(250));
    }

    [Fact]
    public void Seconds_WhenCalledOnInt_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 45.Seconds();

        // Assert
        result.Should().Be(TimeSpan.FromSeconds(45));
    }

    [Fact]
    public void Minutes_WhenCalledOnInt_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 5.Minutes();

        // Assert
        result.Should().Be(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void Hours_WhenCalledOnInt_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 3.Hours();

        // Assert
        result.Should().Be(TimeSpan.FromHours(3));
    }

    [Fact]
    public void Days_WhenCalledOnInt_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 2.Days();

        // Assert
        result.Should().Be(TimeSpan.FromDays(2));
    }

    [Fact]
    public void Weeks_WhenCalledOnInt_ShouldCreateSevenDaysPerWeek()
    {
        // Act
        TimeSpan result = 2.Weeks();

        // Assert
        result.Should().Be(TimeSpan.FromDays(14));
    }

    [Fact]
    public void Milliseconds_WhenCalledOnDouble_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 1.5.Milliseconds();

        // Assert
        result.Should().Be(TimeSpan.FromTicks(15_000));
    }

    [Fact]
    public void Seconds_WhenCalledOnDouble_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 1.5.Seconds();

        // Assert
        result.Should().Be(TimeSpan.FromMilliseconds(1500));
    }

    [Fact]
    public void Minutes_WhenCalledOnDouble_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 0.5.Minutes();

        // Assert
        result.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Hours_WhenCalledOnDouble_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 1.5.Hours();

        // Assert
        result.Should().Be(TimeSpan.FromMinutes(90));
    }

    [Fact]
    public void Days_WhenCalledOnDouble_ShouldCreateTimeSpan()
    {
        // Act
        TimeSpan result = 0.5.Days();

        // Assert
        result.Should().Be(TimeSpan.FromHours(12));
    }

    [Fact]
    public void Weeks_WhenCalledOnDouble_ShouldCreateSevenDaysPerWeek()
    {
        // Act
        TimeSpan result = 0.5.Weeks();

        // Assert
        result.Should().Be(TimeSpan.FromHours(84));
    }

    [Fact]
    public void Before_WhenGivenDateTime_ShouldSubtractSpan()
    {
        // Act
        DateTime result = 2.Hours().Before(Moment);

        // Assert
        result.Should().Be(new DateTime(2024, 5, 15, 10, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void After_WhenGivenDateTime_ShouldAddSpan()
    {
        // Act
        DateTime result = 30.Minutes().After(Moment);

        // Assert
        result.Should().Be(new DateTime(2024, 5, 15, 12, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Before_WhenGivenDateTimeOffset_ShouldSubtractSpanAndKeepOffset()
    {
        // Act
        DateTimeOffset result = 1.Days().Before(OffsetMoment);

        // Assert
        result.Should().Be(new DateTimeOffset(2024, 5, 14, 12, 0, 0, TimeSpan.FromHours(3)));
        result.Offset.Should().Be(TimeSpan.FromHours(3));
    }

    [Fact]
    public void After_WhenGivenDateTimeOffset_ShouldAddSpanAndKeepOffset()
    {
        // Act
        DateTimeOffset result = 1.Weeks().After(OffsetMoment);

        // Assert
        result.Should().Be(new DateTimeOffset(2024, 5, 22, 12, 0, 0, TimeSpan.FromHours(3)));
        result.Offset.Should().Be(TimeSpan.FromHours(3));
    }

    [Theory]
    [InlineData("00:00:00", "0 seconds")]
    [InlineData("00:00:01", "1 second")]
    [InlineData("00:00:02", "2 seconds")]
    [InlineData("00:00:00.001", "1 millisecond")]
    [InlineData("00:00:01.5", "1 second, 500 milliseconds")]
    [InlineData("01:30:00", "1 hour, 30 minutes")]
    [InlineData("1.02:30:00", "1 day, 2 hours, 30 minutes")]
    [InlineData("2.01:01:01", "2 days, 1 hour, 1 minute, 1 second")]
    [InlineData("400.00:00:00", "400 days")]
    [InlineData("-00:05:00", "minus 5 minutes")]
    [InlineData("-1.00:00:30", "minus 1 day, 30 seconds")]
    public void ToHumanString_WhenCalled_ShouldDescribeTheDurationInWords(string span, string expected)
    {
        // Act
        string result = TimeSpan.Parse(span, CultureInfo.InvariantCulture).ToHumanString();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(5_000L)]
    [InlineData(-5_000L)]
    public void ToHumanString_WhenDurationIsBelowOneMillisecond_ShouldReturnZeroSeconds(long ticks)
    {
        // Act
        string result = TimeSpan.FromTicks(ticks).ToHumanString();

        // Assert
        result.Should().Be("0 seconds");
    }

    [Theory]
    [InlineData("1.02:30:00", 2, "1 day, 2 hours")]
    [InlineData("1.23:59:59", 1, "1 day")]
    [InlineData("1.00:05:00", 2, "1 day, 5 minutes")]
    [InlineData("00:00:30", 3, "30 seconds")]
    public void ToHumanString_WhenMaxUnitsIsGiven_ShouldDropSmallerUnitsWithoutRounding(
        string span,
        int maxUnits,
        string expected)
    {
        // Act
        string result = TimeSpan.Parse(span, CultureInfo.InvariantCulture).ToHumanString(maxUnits);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToHumanString_WhenMaxUnitsIsBelowOne_ShouldThrowArgumentOutOfRangeException(int maxUnits)
    {
        // Act
        Action act = () => TimeSpan.FromMinutes(5).ToHumanString(maxUnits);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxUnits");
    }

    [Fact]
    public void ToHumanString_WhenCultureIsGerman_ShouldStillUseInvariantDigits()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string result = TimeSpan.FromDays(1234).ToHumanString();

        // Assert
        result.Should().Be("1234 days");
    }

    [Theory]
    [InlineData("1.02:30:00")]
    [InlineData("00:01:30")]
    [InlineData("00:00:01.5")]
    [InlineData("14.00:00:00")]
    [InlineData("03:00:07.012")]
    public void ToHumanString_WhenParsedBackWithToTimeSpan_ShouldRoundTrip(string span)
    {
        // Arrange
        TimeSpan original = TimeSpan.Parse(span, CultureInfo.InvariantCulture);

        // Act
        TimeSpan result = original.ToHumanString().ToTimeSpan();

        // Assert
        result.Should().Be(original);
    }

    [Fact]
    public void ToHumanString_WhenNegativeDurationIsParsedBack_ShouldRoundTrip()
    {
        // Arrange
        TimeSpan original = TimeSpan.FromMinutes(-5);

        // Act
        TimeSpan result = original.ToHumanString().ToTimeSpan();

        // Assert
        result.Should().Be(original);
    }

    [Fact]
    public void ToHumanString_WhenDurationIsMinValue_ShouldNotThrow()
    {
        // Act
        Func<string> act = () => TimeSpan.MinValue.ToHumanString();

        // Assert
        act.Should().NotThrow().Which.Should().StartWith("minus 10675199 days");
    }
}
