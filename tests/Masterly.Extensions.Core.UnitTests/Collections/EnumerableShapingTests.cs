using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableShapingTests
{
    [Fact]
    public void WhereIf_WhenConditionIsTrue_ShouldFilter()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2, 3 }.WhereIf(true, x => x > 1);

        // Assert
        result.Should().Equal(2, 3);
    }

    [Fact]
    public void WhereIf_WhenConditionIsFalse_ShouldReturnSourceUnchanged()
    {
        // Arrange
        int[] source = { 1, 2, 3 };

        // Act
        IEnumerable<int> result = source.WhereIf(false, x => x > 1);

        // Assert
        result.Should().BeSameAs(source);
    }

    [Fact]
    public void WhereIf_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.WhereIf(true, x => x > 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void WhereIf_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.WhereIf(false, (Func<int, bool>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void WhereIf_WhenQueryableAndConditionIsTrue_ShouldReturnFilteredQueryable()
    {
        // Arrange
        IQueryable<int> source = new[] { 1, 2, 3 }.AsQueryable();

        // Act
        IQueryable<int> result = source.WhereIf(true, x => x > 1);

        // Assert
        result.Expression.Should().BeAssignableTo<MethodCallExpression>()
            .Which.Method.Name.Should().Be("Where");
        result.Should().Equal(2, 3);
    }

    [Fact]
    public void WhereIf_WhenQueryableAndConditionIsFalse_ShouldReturnSameQueryable()
    {
        // Arrange
        IQueryable<int> source = new[] { 1, 2, 3 }.AsQueryable();

        // Act
        IQueryable<int> result = source.WhereIf(false, x => x > 1);

        // Assert
        result.Should().BeSameAs(source);
    }

    [Fact]
    public void WhereIf_WhenQueryableIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IQueryable<int> source = null!;

        // Act
        Action act = () => source.WhereIf(true, x => x > 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void WhereIf_WhenQueryablePredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IQueryable<int> source = new[] { 1 }.AsQueryable();

        // Act
        Action act = () => source.WhereIf(true, (Expression<Func<int, bool>>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void Partition_WhenCalled_ShouldSplitIntoMatchedAndUnmatchedKeepingOrder()
    {
        // Act
        (IReadOnlyList<int> matched, IReadOnlyList<int> unmatched) =
            new[] { 1, 2, 3, 4, 5 }.Partition(x => x % 2 == 0);

        // Assert
        matched.Should().Equal(2, 4);
        unmatched.Should().Equal(1, 3, 5);
    }

    [Fact]
    public void Partition_WhenSourceIsEmpty_ShouldReturnTwoEmptyLists()
    {
        // Act
        (IReadOnlyList<int> matched, IReadOnlyList<int> unmatched) =
            Array.Empty<int>().Partition(x => x > 0);

        // Assert
        matched.Should().BeEmpty();
        unmatched.Should().BeEmpty();
    }

    [Fact]
    public void Partition_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Partition(x => x > 0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Partition_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.Partition(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void Pairwise_WhenSequenceHasSeveralItems_ShouldPairEachItemWithPrevious()
    {
        // Act
        List<(int Previous, int Current)> result = new[] { 1, 2, 3 }.Pairwise().ToList();

        // Assert
        result.Should().Equal((1, 2), (2, 3));
    }

    [Theory]
    [InlineData(new int[0])]
    [InlineData(new[] { 1 })]
    public void Pairwise_WhenSequenceHasFewerThanTwoItems_ShouldReturnEmpty(int[] source)
    {
        // Act
        IEnumerable<(int Previous, int Current)> result = source.Pairwise();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Pairwise_WhenResultSelectorGiven_ShouldProjectEachPair()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 4, 9, 16 }.Pairwise((before, after) => after - before);

        // Assert
        result.Should().Equal(3, 5, 7);
    }

    [Fact]
    public void Pairwise_WhenResultSelectorGivenAndSingleItem_ShouldReturnEmpty()
    {
        // Act
        IEnumerable<int> result = new[] { 1 }.Pairwise((before, after) => after - before);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Pairwise_WhenSourceIsNull_ShouldThrowArgumentNullExceptionEagerly()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Pairwise();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Pairwise_WhenResultSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.Pairwise((Func<int, int, int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("resultSelector");
    }
}
