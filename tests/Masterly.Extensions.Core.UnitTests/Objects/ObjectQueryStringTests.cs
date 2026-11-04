using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

internal sealed class Address
{
    public string? City { get; set; }

    public string? Zip { get; set; }
}

internal sealed class LineItem
{
    public string? Name { get; set; }

    public int Quantity { get; set; }
}

internal sealed class SearchQuery
{
    public string? Term { get; set; }

    public int Page { get; set; }

    public Address? Address { get; set; }

    public int[]? Ids { get; set; }

    public List<LineItem>? Items { get; set; }
}

internal sealed class TypedQuery
{
    public decimal Price { get; set; }

    public DateTime At { get; set; }

    public DayOfWeek Day { get; set; }

    public bool Active { get; set; }

    public Guid Id { get; set; }
}

internal sealed class SelfReferencing
{
    public string Name { get; set; } = "loop";

    public SelfReferencing? Self { get; set; }
}

public sealed class ObjectQueryStringTests
{
    [Fact]
    public void ToQueryString_WhenSimplePropertiesSet_ShouldEncodeThemAndSkipNulls()
    {
        // Arrange
        SearchQuery query = new SearchQuery { Term = "a b&c", Page = 2 };

        // Act
        string result = query.ToQueryString();

        // Assert
        result.Should().Be("Term=a%20b%26c&Page=2");
    }

    [Fact]
    public void ToQueryString_WhenPropertyIsNestedObject_ShouldUseDottedKeys()
    {
        // Arrange
        SearchQuery query = new SearchQuery { Page = 1, Address = new Address { City = "Amman", Zip = null } };

        // Act
        string result = query.ToQueryString();

        // Assert
        result.Should().Be("Page=1&Address.City=Amman");
    }

    [Fact]
    public void ToQueryString_WhenPropertyIsArrayOfValues_ShouldRepeatKey()
    {
        // Arrange
        SearchQuery query = new SearchQuery { Page = 1, Ids = new[] { 1, 2 } };

        // Act
        string result = query.ToQueryString();

        // Assert
        result.Should().Be("Page=1&Ids=1&Ids=2");
    }

    [Fact]
    public void ToQueryString_WhenCollectionSeparatorGiven_ShouldJoinValuesIntoOneEncodedPair()
    {
        // Arrange
        SearchQuery query = new SearchQuery { Page = 1, Ids = new[] { 1, 2 } };

        // Act
        string result = query.ToQueryString(collectionSeparator: ",");

        // Assert
        result.Should().Be("Page=1&Ids=1%2C2");
    }

    [Fact]
    public void ToQueryString_WhenPropertyIsListOfObjects_ShouldUseIndexedKeys()
    {
        // Arrange
        SearchQuery query = new SearchQuery
        {
            Page = 1,
            Items = new List<LineItem>
            {
                new LineItem { Name = "pen", Quantity = 2 },
                new LineItem { Name = "ink", Quantity = 1 },
            },
        };

        // Act
        string result = query.ToQueryString();

        // Assert (the key "Items[0].Name" is percent-encoded like every other key)
        Uri.UnescapeDataString(result).Should().Be(
            "Page=1&Items[0].Name=pen&Items[0].Quantity=2&Items[1].Name=ink&Items[1].Quantity=1");
        result.Should().StartWith("Page=1&Items%5B0%5D.Name=pen");
    }

    [Fact]
    public void ToQueryString_WhenValuesAreTyped_ShouldUseInvariantCultureAndIso8601()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");
        TypedQuery query = new TypedQuery
        {
            Price = 1.5m,
            At = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            Day = DayOfWeek.Friday,
            Active = true,
            Id = new Guid("7c9e6679-7425-40de-944b-e07fc1f90ae7"),
        };

        // Act
        string result = query.ToQueryString();

        // Assert
        result.Should().Be(
            "Price=1.5&At=2024-01-02T03%3A04%3A05.0000000Z&Day=Friday&Active=true"
            + "&Id=7c9e6679-7425-40de-944b-e07fc1f90ae7");
    }

    [Fact]
    public void ToQueryString_WhenObjectIsAnonymous_ShouldReadItsProperties()
    {
        // Arrange
        object query = new { q = "x", n = 3 };

        // Act
        string result = query.ToQueryString();

        // Assert
        result.Should().Be("q=x&n=3");
    }

    [Fact]
    public void ToQueryString_WhenAllPropertiesAreNull_ShouldReturnOnlyNonNullValues()
    {
        // Arrange
        Address address = new Address();

        // Act
        string result = address.ToQueryString();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToQueryString_WhenObjectGraphReferencesItself_ShouldThrowInvalidOperationException()
    {
        // Arrange
        SelfReferencing node = new SelfReferencing();
        node.Self = node;

        // Act
        Action act = () => node.ToQueryString();

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ToQueryString_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        SearchQuery query = null!;

        // Act
        Action act = () => query.ToQueryString();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }
}
