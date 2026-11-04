using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableProgressTests
{
    [Fact]
    public void WithProgress_WhenEnumerated_ShouldPairEveryItemWithItsPosition()
    {
        // Arrange
        string[] files = { "a", "b", "c" };

        // Act
        List<(string Item, EnumerationProgress Progress)> result = files.WithProgress().ToList();

        // Assert
        result.Select(pair => pair.Item).Should().Equal("a", "b", "c");
        result.Select(pair => pair.Progress.Index).Should().Equal(0, 1, 2);
        result.Select(pair => pair.Progress.Total).Should().OnlyContain(total => total == 3);
        result[0].Progress.Fraction.Should().Be(0);
        result[1].Progress.Percent.Should().BeApproximately(33.3, 0.1);
        result[2].Progress.IsLast.Should().BeTrue();
        result[2].Progress.Remaining.Should().Be(0);
    }

    [Fact]
    public void WithProgress_WhenSourceIsLazy_ShouldBufferItToKnowTheTotal()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 4).Where(value => value % 2 == 0);

        // Act
        List<(int Item, EnumerationProgress Progress)> result = source.WithProgress().ToList();

        // Assert
        result.Select(pair => pair.Item).Should().Equal(2, 4);
        result.Select(pair => pair.Progress.Total).Should().OnlyContain(total => total == 2);
    }

    [Fact]
    public void WithProgress_WhenSourceIsEmpty_ShouldYieldNothing()
    {
        // Act
        List<(int Item, EnumerationProgress Progress)> result = Array.Empty<int>().WithProgress().ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void WithProgress_WhenSourceIsNull_ShouldThrowAtCallTime()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.WithProgress();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void WithProgress_WhenEnumerated_ShouldReportNonDecreasingElapsedTime()
    {
        // Act
        List<TimeSpan> elapsed = Enumerable.Range(0, 5).WithProgress().Select(pair => pair.Progress.Elapsed).ToList();

        // Assert
        elapsed.Should().BeInAscendingOrder();
        elapsed.Should().OnlyContain(span => span >= TimeSpan.Zero);
    }

    [Fact]
    public void EstimatedRemaining_WhenNothingIsCompleted_ShouldBeNull()
    {
        // Arrange
        EnumerationProgress first = new EnumerationProgress(0, 10, TimeSpan.FromSeconds(1));

        // Assert
        first.EstimatedRemaining.Should().BeNull();
    }

    [Fact]
    public void EstimatedRemaining_WhenSomeAreCompleted_ShouldExtrapolateTheAveragePace()
    {
        // Arrange: 4 items done in 2 seconds → 0.5 s each → 6 remaining items take 3 seconds.
        EnumerationProgress progress = new EnumerationProgress(4, 10, TimeSpan.FromSeconds(2));

        // Assert
        progress.Completed.Should().Be(4);
        progress.EstimatedRemaining.Should().Be(TimeSpan.FromSeconds(3));
    }

    [Theory]
    [InlineData(0, 10, 0.5, "1/10 (0%), 500ms elapsed")]
    [InlineData(2, 10, 1.2, "3/10 (20%), 1.2s elapsed, ~4.8s left")]
    [InlineData(5, 10, 300, "6/10 (50%), 5m 00s elapsed, ~5m 00s left")]
    public void ToString_WhenCalled_ShouldDescribeThePositionForAStatusLine(
        int index,
        int total,
        double elapsedSeconds,
        string expected)
    {
        // Arrange
        EnumerationProgress progress = new EnumerationProgress(index, total, TimeSpan.FromSeconds(elapsedSeconds));

        // Act
        string result = progress.ToString();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Constructor_WhenIndexIsOutsideTotal_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => new EnumerationProgress(3, 3, TimeSpan.Zero);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("index");
    }

    [Fact]
    public void Equals_WhenSameValues_ShouldBeEqual()
    {
        // Arrange
        EnumerationProgress left = new EnumerationProgress(1, 2, TimeSpan.FromSeconds(1));
        EnumerationProgress right = new EnumerationProgress(1, 2, TimeSpan.FromSeconds(1));

        // Assert
        (left == right).Should().BeTrue();
        (left != right).Should().BeFalse();
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void Constructor_WhenTotalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => new EnumerationProgress(0, -1, TimeSpan.Zero);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("total");
    }

    [Fact]
    public void Constructor_WhenIndexIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => new EnumerationProgress(-1, 3, TimeSpan.Zero);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("index");
    }

    [Theory]
    [InlineData(0, 2, 1)]
    [InlineData(1, 3, 1)]
    [InlineData(1, 2, 5)]
    public void Equals_WhenAnyValueDiffers_ShouldNotBeEqual(int index, int total, int elapsedSeconds)
    {
        // Arrange
        EnumerationProgress left = new EnumerationProgress(1, 2, TimeSpan.FromSeconds(1));
        EnumerationProgress right = new EnumerationProgress(index, total, TimeSpan.FromSeconds(elapsedSeconds));

        // Act
        bool equal = left.Equals(right);

        // Assert
        equal.Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void EqualsObject_WhenOtherIsABoxedProgressWithTheSameValues_ShouldReturnTrue()
    {
        // Arrange
        EnumerationProgress progress = new EnumerationProgress(1, 2, TimeSpan.FromSeconds(1));
        object boxed = new EnumerationProgress(1, 2, TimeSpan.FromSeconds(1));

        // Act
        bool result = progress.Equals(boxed);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void EqualsObject_WhenOtherIsNotAProgress_ShouldReturnFalse()
    {
        // Arrange
        EnumerationProgress progress = new EnumerationProgress(1, 2, TimeSpan.FromSeconds(1));

        // Act
        bool equalsText = progress.Equals("1/2");
        bool equalsNull = progress.Equals(null);

        // Assert
        equalsText.Should().BeFalse();
        equalsNull.Should().BeFalse();
    }
}
