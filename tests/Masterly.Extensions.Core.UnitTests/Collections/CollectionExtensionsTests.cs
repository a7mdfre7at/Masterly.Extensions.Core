using System;
using System.Collections.Generic;
using Shouldly;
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
        result.ShouldBeTrue();
    }

    [Fact]
    public void IsNullOrEmpty_WhenCollectionIsEmpty_ShouldReturnTrue()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        bool result = source.IsNullOrEmpty();

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public void IsNullOrEmpty_WhenCollectionHasItems_ShouldReturnFalse()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1 };

        // Act
        bool result = source.IsNullOrEmpty();

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public void AddIfNotContains_WhenItemIsMissing_ShouldAddAndReturnTrue()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        bool result = source.AddIfNotContains(3);

        // Assert
        result.ShouldBeTrue();
        source.ShouldBe(new[] { 1, 2, 3 });
    }

    [Fact]
    public void AddIfNotContains_WhenItemExists_ShouldNotAddAndReturnFalse()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        bool result = source.AddIfNotContains(2);

        // Assert
        result.ShouldBeFalse();
        source.ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void AddIfNotContains_WhenItemIsNullAndMissing_ShouldAddNull()
    {
        // Arrange
        ICollection<string?> source = new List<string?> { "a" };

        // Act
        bool result = source.AddIfNotContains((string?)null);

        // Assert
        result.ShouldBeTrue();
        source.ShouldBe(new[] { "a", null });
    }

    [Fact]
    public void AddIfNotContains_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = null!;

        // Act
        Action act = () => source.AddIfNotContains(1);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void AddIfNotContains_WhenAddingSeveralItems_ShouldReturnOnlyAddedItems()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        IEnumerable<int> result = source.AddIfNotContains(new[] { 2, 3, 3, 4 });

        // Assert
        result.ShouldBe(new[] { 3, 4 });
        source.ShouldBe(new[] { 1, 2, 3, 4 });
    }

    [Fact]
    public void AddIfNotContains_WhenItemsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.AddIfNotContains((IEnumerable<int>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("items");
    }

    [Fact]
    public void AddIfNotContains_WhenSourceIsNullAndItemsGiven_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = null!;

        // Act
        Action act = () => source.AddIfNotContains(new[] { 1 });

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void AddIfNotContains_WhenNoItemMatchesPredicate_ShouldAddCreatedItem()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2 };

        // Act
        bool result = source.AddIfNotContains(x => x > 5, () => 10);

        // Assert
        result.ShouldBeTrue();
        source.ShouldBe(new[] { 1, 2, 10 });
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
        result.ShouldBeFalse();
        factoryCalls.ShouldBe(0);
        source.ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void AddIfNotContains_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.AddIfNotContains(null!, () => 1);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("predicate");
    }

    [Fact]
    public void AddIfNotContains_WhenItemFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.AddIfNotContains(x => x == 1, null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("itemFactory");
    }

    [Fact]
    public void RemoveAll_WhenPredicateMatches_ShouldRemoveAndReturnMatchingItems()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2, 3, 4 };

        // Act
        IList<int> result = source.RemoveAll(x => x % 2 == 0);

        // Assert
        result.ShouldBe(new[] { 2, 4 });
        source.ShouldBe(new[] { 1, 3 });
    }

    [Fact]
    public void RemoveAll_WhenNothingMatches_ShouldReturnEmptyAndKeepItems()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 3 };

        // Act
        IList<int> result = source.RemoveAll(x => x > 10);

        // Assert
        result.ShouldBeEmpty();
        source.ShouldBe(new[] { 1, 3 });
    }

    [Fact]
    public void RemoveAll_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = null!;

        // Act
        Action act = () => source.RemoveAll(x => x > 1);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void RemoveAll_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.RemoveAll((Func<int, bool>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("predicate");
    }

    [Fact]
    public void RemoveAll_WhenItemsGiven_ShouldRemoveEachItem()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2, 3, 4 };

        // Act
        source.RemoveAll(new[] { 2, 4, 9 });

        // Assert
        source.ShouldBe(new[] { 1, 3 });
    }

    [Fact]
    public void RemoveAll_WhenItemsIsTheSourceItself_ShouldRemoveEverything()
    {
        // Arrange
        ICollection<int> source = new List<int> { 1, 2, 3 };

        // Act
        source.RemoveAll(source);

        // Assert
        source.ShouldBeEmpty();
    }

    [Fact]
    public void RemoveAll_WhenItemsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> source = new List<int>();

        // Act
        Action act = () => source.RemoveAll((IEnumerable<int>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("items");
    }
}
