using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

internal sealed record Product(int Id, string Name);

internal sealed record Coded(string? Code, int Value);

internal sealed class ProductNameIgnoreCaseComparer : IEqualityComparer<Product>
{
    public bool Equals(Product? x, Product? y)
    {
        return string.Equals(x?.Name, y?.Name, StringComparison.OrdinalIgnoreCase);
    }

    public int GetHashCode(Product obj)
    {
        return StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name);
    }
}

public sealed class DiffWithTests
{
    private static readonly Product[] OldProducts =
    {
        new Product(1, "a"),
        new Product(2, "b"),
        new Product(3, "c"),
    };

    private static readonly Product[] NewProducts =
    {
        new Product(2, "b"),
        new Product(3, "C"),
        new Product(4, "d"),
    };

    [Fact]
    public void DiffWith_WhenVersionsDiffer_ShouldReportAddedRemovedChangedAndUnchanged()
    {
        // Act
        CollectionDiff<Product> result = OldProducts.DiffWith(NewProducts, p => p.Id);

        // Assert
        result.Added.Should().Equal(new Product(4, "d"));
        result.Removed.Should().Equal(new Product(1, "a"));
        result.Changed.Should().Equal((new Product(3, "c"), new Product(3, "C")));
        result.Unchanged.Should().Equal((new Product(2, "b"), new Product(2, "b")));
        result.HasChanges.Should().BeTrue();
    }

    [Fact]
    public void DiffWith_WhenVersionsAreEqual_ShouldReportNoChanges()
    {
        // Act
        CollectionDiff<Product> result = OldProducts.DiffWith(OldProducts, p => p.Id);

        // Assert
        result.HasChanges.Should().BeFalse();
        result.Unchanged.Should().HaveCount(3);
        result.Added.Should().BeEmpty();
        result.Removed.Should().BeEmpty();
        result.Changed.Should().BeEmpty();
    }

    [Fact]
    public void DiffWith_WhenBothAreEmpty_ShouldReportNoChanges()
    {
        // Act
        CollectionDiff<Product> result = Array.Empty<Product>().DiffWith(Array.Empty<Product>(), p => p.Id);

        // Assert
        result.HasChanges.Should().BeFalse();
    }

    [Fact]
    public void DiffWith_WhenOnlyAdded_ShouldHaveChanges()
    {
        // Act
        CollectionDiff<Product> result = Array.Empty<Product>().DiffWith(NewProducts, p => p.Id);

        // Assert
        result.HasChanges.Should().BeTrue();
        result.Added.Should().Equal(NewProducts);
    }

    [Fact]
    public void DiffWith_WhenValueComparerGiven_ShouldUseItToDetectChanges()
    {
        // Act
        CollectionDiff<Product> result = OldProducts.DiffWith(
            NewProducts,
            p => p.Id,
            new ProductNameIgnoreCaseComparer());

        // Assert
        result.Changed.Should().BeEmpty();
        result.Unchanged.Should().HaveCount(2);
    }

    [Fact]
    public void DiffWith_WhenKeyComparerGiven_ShouldUseItToMatchItems()
    {
        // Arrange
        Coded[] oldItems = { new Coded("abc", 1) };
        Coded[] newItems = { new Coded("ABC", 1) };

        // Act
        CollectionDiff<Coded> result = oldItems.DiffWith(
            newItems,
            c => c.Code,
            EqualityComparer<Coded>.Default,
            StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Added.Should().BeEmpty();
        result.Removed.Should().BeEmpty();
        result.Changed.Should().ContainSingle();
    }

    [Fact]
    public void DiffWith_WhenKeysAreNull_ShouldMatchNullKeysWithEachOther()
    {
        // Arrange
        Coded[] oldItems = { new Coded(null, 1), new Coded("x", 1) };
        Coded[] newItems = { new Coded(null, 2) };

        // Act
        CollectionDiff<Coded> result = oldItems.DiffWith(newItems, c => c.Code);

        // Assert
        result.Changed.Should().Equal((new Coded(null, 1), new Coded(null, 2)));
        result.Removed.Should().Equal(new Coded("x", 1));
        result.Added.Should().BeEmpty();
    }

    [Fact]
    public void DiffWith_WhenNewVersionHasDuplicateKey_ShouldThrowArgumentException()
    {
        // Arrange
        Product[] newItems = { new Product(1, "a"), new Product(1, "b") };

        // Act
        Action act = () => OldProducts.DiffWith(newItems, p => p.Id);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("newItems");
    }

    [Fact]
    public void DiffWith_WhenOldVersionHasDuplicateKey_ShouldThrowArgumentException()
    {
        // Arrange
        Product[] oldItems = { new Product(1, "a"), new Product(1, "b") };

        // Act
        Action act = () => oldItems.DiffWith(NewProducts, p => p.Id);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("oldItems");
    }

    [Fact]
    public void DiffWith_WhenOldItemsIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Product> oldItems = null!;

        // Act
        Action act = () => oldItems.DiffWith(NewProducts, p => p.Id);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("oldItems");
    }

    [Fact]
    public void DiffWith_WhenNewItemsIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => OldProducts.DiffWith(null!, p => p.Id);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("newItems");
    }

    [Fact]
    public void DiffWith_WhenKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => OldProducts.DiffWith(NewProducts, (Func<Product, int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("keySelector");
    }
}
