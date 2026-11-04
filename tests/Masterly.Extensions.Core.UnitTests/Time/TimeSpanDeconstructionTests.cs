using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Time;

public sealed class TimeSpanDeconstructionTests
{
    [Fact]
    public void Deconstruct_WhenThreeVariables_ShouldFoldDaysIntoHours()
    {
        // Act
        (int hours, int minutes, int seconds) = new TimeSpan(1, 2, 30, 0);

        // Assert
        hours.Should().Be(26);
        minutes.Should().Be(30);
        seconds.Should().Be(0);
    }

    [Fact]
    public void Deconstruct_WhenThreeVariablesAndShortDuration_ShouldReturnComponents()
    {
        // Act
        (int hours, int minutes, int seconds) = new TimeSpan(0, 5, 45, 12, 500);

        // Assert
        hours.Should().Be(5);
        minutes.Should().Be(45);
        seconds.Should().Be(12);
    }

    [Fact]
    public void Deconstruct_WhenThreeVariablesAndNegative_ShouldReturnNegativeParts()
    {
        // Act
        (int hours, int minutes, int seconds) = -new TimeSpan(1, 30, 15);

        // Assert
        hours.Should().Be(-1);
        minutes.Should().Be(-30);
        seconds.Should().Be(-15);
    }

    [Fact]
    public void Deconstruct_WhenThreeVariablesAndZero_ShouldReturnZeros()
    {
        // Act
        (int hours, int minutes, int seconds) = TimeSpan.Zero;

        // Assert
        hours.Should().Be(0);
        minutes.Should().Be(0);
        seconds.Should().Be(0);
    }

    [Fact]
    public void Deconstruct_WhenFourVariables_ShouldReturnDaysHoursMinutesAndSeconds()
    {
        // Act
        (int days, int hours, int minutes, int seconds) = new TimeSpan(1, 2, 30, 45, 500);

        // Assert
        days.Should().Be(1);
        hours.Should().Be(2);
        minutes.Should().Be(30);
        seconds.Should().Be(45);
    }

    [Fact]
    public void Deconstruct_WhenFourVariablesAndNegative_ShouldReturnNegativeParts()
    {
        // Act
        (int days, int hours, int minutes, int seconds) = -new TimeSpan(3, 4, 5, 6);

        // Assert
        days.Should().Be(-3);
        hours.Should().Be(-4);
        minutes.Should().Be(-5);
        seconds.Should().Be(-6);
    }
}
