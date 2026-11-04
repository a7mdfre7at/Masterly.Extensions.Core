using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableNaturalOrderTests
{
    private sealed record Document(string? Name, int Id);

    [Fact]
    public void OrderByNatural_WhenNamesHaveNumbers_ShouldSortNumericallyIgnoringCase()
    {
        // Arrange
        string[] names = { "img12.png", "img2.png", "IMG1.png", "img10.png" };

        // Act
        string[] sorted = names.OrderByNatural().ToArray();

        // Assert
        sorted.Should().Equal("IMG1.png", "img2.png", "img10.png", "img12.png");
    }

    [Fact]
    public void OrderByNatural_WhenSequenceIsEmpty_ShouldReturnEmpty()
    {
        // Act
        string[] sorted = Array.Empty<string>().OrderByNatural().ToArray();

        // Assert
        sorted.Should().BeEmpty();
    }

    [Fact]
    public void OrderByNatural_WhenChainedWithThenBy_ShouldKeepTheOrderedShape()
    {
        // Arrange
        string[] names = { "b2", "a2", "a10" };

        // Act
        string[] sorted = names.OrderByNatural().ThenBy(name => name.Length).ToArray();

        // Assert
        sorted.Should().Equal("a2", "a10", "b2");
    }

    [Fact]
    public void OrderByNatural_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<string> source = null!;

        // Act
        Action act = () => source.OrderByNatural();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void OrderByNaturalDescending_WhenNamesHaveNumbers_ShouldSortLargestFirst()
    {
        // Arrange
        string[] names = { "v1.2.9", "v1.2.10", "v1.10.0" };

        // Act
        string[] sorted = names.OrderByNaturalDescending().ToArray();

        // Assert
        sorted.Should().Equal("v1.10.0", "v1.2.10", "v1.2.9");
    }

    [Fact]
    public void OrderByNaturalDescending_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<string> source = null!;

        // Act
        Action act = () => source.OrderByNaturalDescending();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void OrderByNatural_WithKey_ShouldSortByTheKeyAndKeepTiesStable()
    {
        // Arrange
        Document[] documents =
        {
            new Document("Chapter 10", 1),
            new Document("chapter 2", 2),
            new Document("Chapter 2", 3),
            new Document(null, 4),
        };

        // Act
        int[] ids = documents.OrderByNatural(document => document.Name).Select(document => document.Id).ToArray();

        // Assert
        ids.Should().Equal(4, 2, 3, 1);
    }

    [Fact]
    public void OrderByNatural_WithKey_WhenKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<Document, string?> keySelector = null!;

        // Act
        Action act = () => Array.Empty<Document>().OrderByNatural(keySelector);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("keySelector");
    }

    [Fact]
    public void OrderByNatural_WithKey_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Document> source = null!;

        // Act
        Action act = () => source.OrderByNatural(document => document.Name);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void OrderByNaturalDescending_WithKey_ShouldSortByTheKeyLargestFirst()
    {
        // Arrange
        Document[] documents =
        {
            new Document("Chapter 2", 1),
            new Document("Chapter 10", 2),
            new Document(null, 3),
        };

        // Act
        int[] ids = documents
            .OrderByNaturalDescending(document => document.Name)
            .Select(document => document.Id)
            .ToArray();

        // Assert
        ids.Should().Equal(2, 1, 3);
    }

    [Fact]
    public void OrderByNaturalDescending_WithKey_WhenKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<Document, string?> keySelector = null!;

        // Act
        Action act = () => Array.Empty<Document>().OrderByNaturalDescending(keySelector);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("keySelector");
    }
}
