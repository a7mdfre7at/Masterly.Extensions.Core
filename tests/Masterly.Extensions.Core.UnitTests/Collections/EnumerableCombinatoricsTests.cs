using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableCombinatoricsTests
{
    [Fact]
    public void Permutations_WhenThreeItems_ShouldYieldAllSixInLexicographicOrder()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2, 3 }.Permutations().ToList();

        // Assert
        result.Should().HaveCount(6);
        result[0].Should().Equal(1, 2, 3);
        result[1].Should().Equal(1, 3, 2);
        result[2].Should().Equal(2, 1, 3);
        result[3].Should().Equal(2, 3, 1);
        result[4].Should().Equal(3, 1, 2);
        result[5].Should().Equal(3, 2, 1);
    }

    [Fact]
    public void Permutations_WhenFourItems_ShouldYieldTwentyFourDistinctOrderings()
    {
        // Act
        List<string> result = "abcd".Permutations().Select(p => new string(p.ToArray())).ToList();

        // Assert
        result.Should().HaveCount(24);
        result.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Permutations_WhenSequenceIsEmpty_ShouldYieldOneEmptyPermutation()
    {
        // Act
        List<IReadOnlyList<int>> result = Array.Empty<int>().Permutations().ToList();

        // Assert
        result.Should().ContainSingle().Which.Should().BeEmpty();
    }

    [Fact]
    public void Permutations_WhenSequenceHasOneItem_ShouldYieldOnePermutation()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 7 }.Permutations().ToList();

        // Assert
        result.Should().ContainSingle().Which.Should().Equal(7);
    }

    [Fact]
    public void Permutations_WhenEnumerated_ShouldYieldIndependentLists()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2 }.Permutations().ToList();

        // Assert
        result[0].Should().NotBeSameAs(result[1]);
        result[0].Should().Equal(1, 2);
    }

    [Fact]
    public void Permutations_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Permutations();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Combinations_WhenSizeIsTwoOfThree_ShouldYieldThreePairsInSourceOrder()
    {
        // Act
        List<IReadOnlyList<string>> result = new[] { "a", "b", "c" }.Combinations(2).ToList();

        // Assert
        result.Should().HaveCount(3);
        result[0].Should().Equal("a", "b");
        result[1].Should().Equal("a", "c");
        result[2].Should().Equal("b", "c");
    }

    [Fact]
    public void Combinations_WhenSizeIsThreeOfFive_ShouldYieldTenAscendingCombinations()
    {
        // Act
        List<IReadOnlyList<int>> result = Enumerable.Range(1, 5).Combinations(3).ToList();

        // Assert
        result.Should().HaveCount(10);
        result.Select(c => string.Join("", c)).Should().OnlyHaveUniqueItems();
        result.Should().AllSatisfy(c => c.Should().BeInAscendingOrder());
    }

    [Fact]
    public void Combinations_WhenSizeEqualsCount_ShouldYieldTheWholeSequenceOnce()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2 }.Combinations(2).ToList();

        // Assert
        result.Should().ContainSingle().Which.Should().Equal(1, 2);
    }

    [Fact]
    public void Combinations_WhenSizeIsZero_ShouldYieldOneEmptyCombination()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2 }.Combinations(0).ToList();

        // Assert
        result.Should().ContainSingle().Which.Should().BeEmpty();
    }

    [Fact]
    public void Combinations_WhenSizeExceedsCount_ShouldYieldNothing()
    {
        // Act
        IEnumerable<IReadOnlyList<int>> result = new[] { 1, 2 }.Combinations(3);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Combinations_WhenSizeIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => new[] { 1 }.Combinations(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("size");
    }

    [Fact]
    public void Combinations_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Combinations(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void PowerSet_WhenTwoItems_ShouldYieldFourSubsetsInBitmaskOrder()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2 }.PowerSet().ToList();

        // Assert
        result.Should().HaveCount(4);
        result[0].Should().BeEmpty();
        result[1].Should().Equal(1);
        result[2].Should().Equal(2);
        result[3].Should().Equal(1, 2);
    }

    [Fact]
    public void PowerSet_WhenSequenceIsEmpty_ShouldYieldOneEmptySubset()
    {
        // Act
        List<IReadOnlyList<int>> result = Array.Empty<int>().PowerSet().ToList();

        // Assert
        result.Should().ContainSingle().Which.Should().BeEmpty();
    }

    [Fact]
    public void PowerSet_WhenTenItems_ShouldYield1024Subsets()
    {
        // Act
        int count = Enumerable.Range(1, 10).PowerSet().Count();

        // Assert
        count.Should().Be(1024);
    }

    [Fact]
    public void PowerSet_WhenMoreThanThirtyItems_ShouldThrowArgumentExceptionAtCallTime()
    {
        // Act
        Action act = () => Enumerable.Range(1, 31).PowerSet();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void PowerSet_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.PowerSet();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }
}
