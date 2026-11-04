using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class RangeExtensionsTests
{
    [Fact]
    public void GetEnumerator_WhenUsedInForeach_ShouldYieldStartUpToExclusiveEnd()
    {
        // Act
        List<int> result = Enumerate(0..3);

        // Assert
        result.Should().Equal(0, 1, 2);
    }

    [Fact]
    public void GetEnumerator_WhenStartIsOmitted_ShouldStartAtZero()
    {
        // Act
        List<int> result = Enumerate(..2);

        // Assert
        result.Should().Equal(0, 1);
    }

    [Fact]
    public void GetEnumerator_WhenStartEqualsEnd_ShouldYieldNothing()
    {
        // Act
        List<int> result = Enumerate(5..5);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetEnumerator_WhenStartIsAfterEnd_ShouldYieldNothing()
    {
        // Act
        List<int> result = Enumerate(5..2);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetEnumerator_WhenStartIsFromEnd_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (^1..).GetEnumerator();

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void GetEnumerator_WhenEndIsFromEnd_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (0..^0).GetEnumerator();

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void GetEnumerator_WhenEndIsOpen_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (3..).GetEnumerator();

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Step_WhenStepIsPositive_ShouldYieldEveryStepUpToExclusiveEnd()
    {
        // Act
        IEnumerable<int> result = (0..20).Step(5);

        // Assert
        result.Should().Equal(0, 5, 10, 15);
    }

    [Fact]
    public void Step_WhenStepDoesNotLandOnEnd_ShouldStopBeforeEnd()
    {
        // Act
        IEnumerable<int> result = (1..10).Step(4);

        // Assert
        result.Should().Equal(1, 5, 9);
    }

    [Fact]
    public void Step_WhenStepIsNegative_ShouldCountDownTowardsExclusiveEnd()
    {
        // Act
        IEnumerable<int> result = (10..0).Step(-3);

        // Assert
        result.Should().Equal(10, 7, 4, 1);
    }

    [Fact]
    public void Step_WhenStepIsPositiveButStartIsAfterEnd_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = (10..0).Step(2);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Step_WhenStepIsNegativeButStartIsBeforeEnd_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = (0..10).Step(-2);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Step_WhenSteppingPastIntMaxValue_ShouldNotOverflow()
    {
        // Act
        IEnumerable<int> result = ((int.MaxValue - 4)..int.MaxValue).Step(3);

        // Assert
        result.Should().Equal(int.MaxValue - 4, int.MaxValue - 1);
    }

    [Fact]
    public void Step_WhenStepIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => (0..10).Step(0);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("step");
    }

    [Fact]
    public void Step_WhenStartIsFromEnd_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (^1..).Step(1);

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void AsEnumerable_WhenFollowedByLinq_ShouldExposeTheNumbers()
    {
        // Act
        int result = (1..6).AsEnumerable().Sum();

        // Assert
        result.Should().Be(15);
    }

    [Fact]
    public void AsEnumerable_WhenEndIsOpen_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (3..).AsEnumerable();

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Select_WhenUsedInQuerySyntax_ShouldProjectEveryNumber()
    {
        // Act
        IEnumerable<string> result = from i in 0..3 select $"#{i}";

        // Assert
        result.Should().Equal("#0", "#1", "#2");
    }

    [Fact]
    public void Where_WhenUsedInQuerySyntax_ShouldFilterThenProject()
    {
        // Act
        IEnumerable<int> result = from i in 0..10 where i % 2 == 0 select i * i;

        // Assert
        result.Should().Equal(0, 4, 16, 36, 64);
    }

    [Fact]
    public void SelectMany_WhenQueryCombinesTwoRanges_ShouldYieldEveryPairInOrder()
    {
        // Act
        IEnumerable<(int X, int Y)> result = from x in 0..2 from y in 0..3 select (x, y);

        // Assert
        result.Should().Equal((0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2));
    }

    [Fact]
    public void SelectMany_WhenInnerRangeDependsOnOuterNumber_ShouldYieldTriangle()
    {
        // Act
        IEnumerable<(int X, int Y)> result = from x in 0..3 from y in 0..x select (x, y);

        // Assert
        result.Should().Equal((1, 0), (2, 0), (2, 1));
    }

    [Fact]
    public void SelectMany_WhenQueryCombinesRangeWithSequence_ShouldYieldEveryCombination()
    {
        // Act
        IEnumerable<string> result = from i in 0..3 from letter in new[] { "a", "b" } select $"{i}{letter}";

        // Assert
        result.Should().Equal("0a", "0b", "1a", "1b", "2a", "2b");
    }

    [Fact]
    public void SelectMany_WhenQueryAlsoFilters_ShouldApplyTheFilterToEachPair()
    {
        // Act
        IEnumerable<int> result = from x in 0..4 from y in 0..4 where x == y select (x * 10) + y;

        // Assert
        result.Should().Equal(0, 11, 22, 33);
    }

    [Fact]
    public void Select_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> selector = null!;

        // Act
        Action act = () => (0..3).Select(selector);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void Select_WhenRangeHasNoFixedBounds_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (0..^1).Select(i => i);

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Where_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, bool> predicate = null!;

        // Act
        Action act = () => (0..3).Where(predicate);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void SelectMany_WhenInnerRangeSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, Range> innerRangeSelector = null!;

        // Act
        Action act = () => (0..3).SelectMany(innerRangeSelector, (x, y) => x + y);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("innerRangeSelector");
    }

    [Fact]
    public void SelectMany_WhenRangeResultSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int, int> resultSelector = null!;

        // Act
        Action act = () => (0..3).SelectMany(x => 0..x, resultSelector);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("resultSelector");
    }

    [Fact]
    public void SelectMany_WhenCollectionSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, IEnumerable<string>> collectionSelector = null!;

        // Act
        Action act = () => (0..3).SelectMany(collectionSelector, (number, text) => $"{number}{text}");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("collectionSelector");
    }

    [Fact]
    public void SelectMany_WhenSequenceResultSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, string, string> resultSelector = null!;

        // Act
        Action act = () => (0..3).SelectMany(_ => new[] { "a" }, resultSelector);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("resultSelector");
    }

    [Fact]
    public void GetEnumerator_WhenQueryExtensionsExist_ShouldStillWorkInForeach()
    {
        // Act
        List<int> result = Enumerate(2..5);

        // Assert
        result.Should().Equal(2, 3, 4);
    }

    private static List<int> Enumerate(Range range)
    {
        List<int> numbers = new List<int>();
        foreach (int number in range)
        {
            numbers.Add(number);
        }

        return numbers;
    }
}
