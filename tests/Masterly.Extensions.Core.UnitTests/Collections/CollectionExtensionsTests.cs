using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class CollectionExtensionsTests
{
    [Fact]
    public void IsNullOrEmpty_WhenCollectionIsNull_ShouldReturnTrue()
    {
        // Arrange
        ICollection<int>? source = null;

        // Act
        bool result = source.IsNullOrEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsNullOrEmpty_WhenCollectionIsEmpty_ShouldReturnTrue()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        bool result = source.IsNullOrEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsNullOrEmpty_WhenCollectionHasItems_ShouldReturnFalse()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1 };

        // Act
        bool result = source.IsNullOrEmpty();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void AddIfNotContains_WhenItemIsMissing_ShouldAddAndReturnTrue()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        bool result = source.AddIfNotContains(3);

        // Assert
        result.Should().BeTrue();
        source.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void AddIfNotContains_WhenItemExists_ShouldNotAddAndReturnFalse()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        bool result = source.AddIfNotContains(2);

        // Assert
        result.Should().BeFalse();
        source.Should().Equal(1, 2);
    }

    [Fact]
    public void AddIfNotContains_WhenItemIsNullAndMissing_ShouldAddNull()
    {
        // Arrange
        ICollection<string?> source = new List<string?> { "a" };

        // Act
        bool result = source.AddIfNotContains((string?)null);

        // Assert
        result.Should().BeTrue();
        source.Should().Equal("a", null);
    }

    [Fact]
    public void AddIfNotContains_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = null!;

        // Act
        Action act = () => source.AddIfNotContains(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void AddIfNotContains_WhenAddingSeveralItems_ShouldReturnOnlyAddedItems()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        IEnumerable<int> result = source.AddIfNotContains(new[] { 2, 3, 3, 4 });

        // Assert
        result.Should().Equal(3, 4);
        source.Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public void AddIfNotContains_WhenItemsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.AddIfNotContains((IEnumerable<int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("items");
    }

    [Fact]
    public void AddIfNotContains_WhenSourceIsNullAndItemsGiven_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = null!;

        // Act
        Action act = () => source.AddIfNotContains(new[] { 1 });

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void AddIfNotContains_WhenNoItemMatchesPredicate_ShouldAddCreatedItem()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        bool result = source.AddIfNotContains(x => x > 5, () => 10);

        // Assert
        result.Should().BeTrue();
        source.Should().Equal(1, 2, 10);
    }

    [Fact]
    public void AddIfNotContains_WhenAnItemMatchesPredicate_ShouldNotCallFactory()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };
        int factoryCalls = 0;

        // Act
        bool result = source.AddIfNotContains(x => x == 2, () => ++factoryCalls);

        // Assert
        result.Should().BeFalse();
        factoryCalls.Should().Be(0);
        source.Should().Equal(1, 2);
    }

    [Fact]
    public void AddIfNotContains_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.AddIfNotContains(null!, () => 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void AddIfNotContains_WhenItemFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.AddIfNotContains(x => x == 1, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("itemFactory");
    }

    [Fact]
    public void RemoveAll_WhenPredicateMatches_ShouldRemoveAndReturnMatchingItems()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2, 3, 4 };

        // Act
        IList<int> result = source.RemoveAll(x => x % 2 == 0);

        // Assert
        result.Should().Equal(2, 4);
        source.Should().Equal(1, 3);
    }

    [Fact]
    public void RemoveAll_WhenNothingMatches_ShouldReturnEmptyAndKeepItems()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 3 };

        // Act
        IList<int> result = source.RemoveAll(x => x > 10);

        // Assert
        result.Should().BeEmpty();
        source.Should().Equal(1, 3);
    }

    [Fact]
    public void RemoveAll_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = null!;

        // Act
        Action act = () => source.RemoveAll(x => x > 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void RemoveAll_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.RemoveAll((Func<int, bool>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void RemoveAll_WhenItemsGiven_ShouldRemoveEachItem()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2, 3, 4 };

        // Act
        source.RemoveAll(new[] { 2, 4, 9 });

        // Assert
        source.Should().Equal(1, 3);
    }

    [Fact]
    public void RemoveAll_WhenItemsIsTheSourceItself_ShouldRemoveEverything()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2, 3 };

        // Act
        source.RemoveAll(source);

        // Assert
        source.Should().BeEmpty();
    }

    [Fact]
    public void RemoveAll_WhenItemsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.RemoveAll((IEnumerable<int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("items");
    }
}
