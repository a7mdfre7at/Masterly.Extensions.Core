using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class ComparableExtensionsTests
{
    [Theory]
    [InlineData(5, 1, 10, true)]
    [InlineData(1, 1, 10, true)]
    [InlineData(10, 1, 10, true)]
    [InlineData(0, 1, 10, false)]
    [InlineData(11, 1, 10, false)]
    public void IsBetween_WhenCalled_ShouldTreatBoundsAsInclusive(int value, int min, int max, bool expected)
    {
        // Act
        bool result = value.IsBetween(min, max);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsBetween_WhenValueIsDate_ShouldCompareDates()
    {
        // Arrange
        DateTime value = new DateTime(2024, 5, 15);

        // Act
        bool result = value.IsBetween(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31));

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBetween_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string value = null!;

        // Act
        Action act = () => value.IsBetween("a", "z");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Theory]
    [InlineData(150, 0, 100, 100)]
    [InlineData(-5, 0, 100, 0)]
    [InlineData(50, 0, 100, 50)]
    [InlineData(0, 0, 100, 0)]
    [InlineData(7, 7, 7, 7)]
    public void Clamp_WhenCalled_ShouldLimitValueToRange(int value, int min, int max, int expected)
    {
        // Act
        int result = value.Clamp(min, max);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Clamp_WhenValueIsString_ShouldUseStringOrdering()
    {
        // Act
        string result = "m".Clamp("a", "f");

        // Assert
        result.Should().Be("f");
    }

    [Fact]
    public void Clamp_WhenMinIsGreaterThanMax_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => 5.Clamp(10, 1);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("min");
    }

    [Fact]
    public void Clamp_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string value = null!;

        // Act
        Action act = () => value.Clamp("a", "z");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Fact]
    public void Clamp_WhenMinIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "m".Clamp(null!, "z");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("min");
    }

    [Theory]
    [InlineData(1, 5, 3, 8, true)]
    [InlineData(3, 8, 1, 5, true)]
    [InlineData(1, 10, 3, 5, true)]
    [InlineData(3, 5, 1, 10, true)]
    [InlineData(1, 5, 1, 5, true)]
    [InlineData(1, 5, 5, 8, false)]
    [InlineData(5, 8, 1, 5, false)]
    [InlineData(1, 3, 6, 8, false)]
    [InlineData(6, 8, 1, 3, false)]
    [InlineData(3, 3, 3, 3, false)]
    [InlineData(5, 5, 1, 5, false)]
    [InlineData(1, 1, 1, 5, false)]
    public void Overlaps_WhenRangesAreCompared_ShouldTreatThemAsHalfOpen(
        int start,
        int end,
        int otherStart,
        int otherEnd,
        bool expected)
    {
        // Act
        bool result = (start, end).Overlaps((otherStart, otherEnd));

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(3, 3, 1, 5)]
    [InlineData(1, 5, 3, 3)]
    public void Overlaps_WhenOneRangeIsEmpty_ShouldNotOverlap(int start, int end, int otherStart, int otherEnd)
    {
        // Act
        bool result = (start, end).Overlaps((otherStart, otherEnd));

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Overlaps_WhenBookingsTouchAtTheHour_ShouldNotOverlap()
    {
        // Arrange
        DateTime nine = new DateTime(2024, 5, 1, 9, 0, 0);
        DateTime two = new DateTime(2024, 5, 1, 14, 0, 0);
        DateTime five = new DateTime(2024, 5, 1, 17, 0, 0);

        // Act
        bool result = (nine, two).Overlaps((two, five));

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Overlaps_WhenDateRangesShareAnHour_ShouldOverlap()
    {
        // Arrange
        DateTime nine = new DateTime(2024, 5, 1, 9, 0, 0);
        DateTime one = new DateTime(2024, 5, 1, 13, 0, 0);
        DateTime two = new DateTime(2024, 5, 1, 14, 0, 0);
        DateTime five = new DateTime(2024, 5, 1, 17, 0, 0);

        // Act
        bool result = (nine, two).Overlaps((one, five));

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Overlaps_WhenTimeSpanRangesOverlap_ShouldReturnTrue()
    {
        // Arrange
        (TimeSpan Start, TimeSpan End) morning = (TimeSpan.FromHours(8), TimeSpan.FromHours(12));
        (TimeSpan Start, TimeSpan End) brunch = (TimeSpan.FromHours(11), TimeSpan.FromHours(13));

        // Act
        bool result = morning.Overlaps(brunch);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Overlaps_WhenFirstRangeEndsBeforeItStarts_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => (5, 1).Overlaps((1, 3));

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("range");
    }

    [Fact]
    public void Overlaps_WhenOtherRangeEndsBeforeItStarts_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => (1, 3).Overlaps((5, 1));

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("other");
    }

    [Fact]
    public void Overlaps_WhenStringRangeHasANullBound_ShouldThrowArgumentException()
    {
        // Arrange
        (string Start, string End) range = (null!, "m");

        // Act
        Action act = () => range.Overlaps(("a", "z"));

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("range");
    }

    [Theory]
    [InlineData(9, true)]
    [InlineData(12, true)]
    [InlineData(16, true)]
    [InlineData(17, false)]
    [InlineData(8, false)]
    [InlineData(20, false)]
    public void Includes_WhenValueIsChecked_ShouldIncludeTheStartAndExcludeTheEnd(int hour, bool expected)
    {
        // Act
        bool result = (9, 17).Includes(hour);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Includes_WhenRangeIsEmpty_ShouldIncludeNothing()
    {
        // Act
        bool result = (5, 5).Includes(5);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Includes_WhenDateIsInsideTheRange_ShouldReturnTrue()
    {
        // Arrange
        (DateTime Start, DateTime End) january = (new DateTime(2024, 1, 1), new DateTime(2024, 2, 1));

        // Act
        bool result = january.Includes(new DateTime(2024, 1, 31, 23, 59, 59));

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Includes_WhenStringValueIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => ("a", "m").Includes(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Fact]
    public void Includes_WhenRangeEndsBeforeItStarts_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => (17, 9).Includes(10);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("range");
    }
}
