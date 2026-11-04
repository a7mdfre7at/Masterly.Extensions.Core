using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Time;

public sealed class DateTimeDeconstructionTests
{
    [Fact]
    public void Deconstruct_WhenThreeVariables_ShouldReturnYearMonthAndDay()
    {
        // Act
        (int year, int month, int day) = new DateTime(2024, 5, 17);

        // Assert
        year.Should().Be(2024);
        month.Should().Be(5);
        day.Should().Be(17);
    }

    [Fact]
    public void Deconstruct_WhenThreeVariablesAndValueHasTime_ShouldIgnoreTheTime()
    {
        // Act
        (int year, int month, int day) = new DateTime(2024, 12, 31, 23, 59, 59, DateTimeKind.Utc);

        // Assert
        year.Should().Be(2024);
        month.Should().Be(12);
        day.Should().Be(31);
    }

    [Fact]
    public void Deconstruct_WhenSixVariables_ShouldReturnDateAndTimeToTheSecond()
    {
        // Act
        (int year, int month, int day, int hour, int minute, int second) =
            new DateTime(2024, 5, 17, 14, 30, 15, 999);

        // Assert
        year.Should().Be(2024);
        month.Should().Be(5);
        day.Should().Be(17);
        hour.Should().Be(14);
        minute.Should().Be(30);
        second.Should().Be(15);
    }

    [Fact]
    public void Deconstruct_WhenCalledExplicitly_ShouldFillEveryOutParameter()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 17, 14, 30, 15);

        // Act
        DateTimeExtensions.Deconstruct(value, out int year, out int month, out int day);

        // Assert
        year.Should().Be(2024);
        month.Should().Be(5);
        day.Should().Be(17);
    }
}
