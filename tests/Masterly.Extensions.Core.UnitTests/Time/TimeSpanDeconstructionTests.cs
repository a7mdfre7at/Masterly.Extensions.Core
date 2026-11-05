using System;
using Shouldly;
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
        hours.ShouldBe(26);
        minutes.ShouldBe(30);
        seconds.ShouldBe(0);
    }

    [Fact]
    public void Deconstruct_WhenThreeVariablesAndShortDuration_ShouldReturnComponents()
    {
        // Act
        (int hours, int minutes, int seconds) = new TimeSpan(0, 5, 45, 12, 500);

        // Assert
        hours.ShouldBe(5);
        minutes.ShouldBe(45);
        seconds.ShouldBe(12);
    }

    [Fact]
    public void Deconstruct_WhenThreeVariablesAndNegative_ShouldReturnNegativeParts()
    {
        // Act
        (int hours, int minutes, int seconds) = -new TimeSpan(1, 30, 15);

        // Assert
        hours.ShouldBe(-1);
        minutes.ShouldBe(-30);
        seconds.ShouldBe(-15);
    }

    [Fact]
    public void Deconstruct_WhenThreeVariablesAndZero_ShouldReturnZeros()
    {
        // Act
        (int hours, int minutes, int seconds) = TimeSpan.Zero;

        // Assert
        hours.ShouldBe(0);
        minutes.ShouldBe(0);
        seconds.ShouldBe(0);
    }

    [Fact]
    public void Deconstruct_WhenFourVariables_ShouldReturnDaysHoursMinutesAndSeconds()
    {
        // Act
        (int days, int hours, int minutes, int seconds) = new TimeSpan(1, 2, 30, 45, 500);

        // Assert
        days.ShouldBe(1);
        hours.ShouldBe(2);
        minutes.ShouldBe(30);
        seconds.ShouldBe(45);
    }

    [Fact]
    public void Deconstruct_WhenFourVariablesAndNegative_ShouldReturnNegativeParts()
    {
        // Act
        (int days, int hours, int minutes, int seconds) = -new TimeSpan(3, 4, 5, 6);

        // Assert
        days.ShouldBe(-3);
        hours.ShouldBe(-4);
        minutes.ShouldBe(-5);
        seconds.ShouldBe(-6);
    }
}
