using System;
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
}
