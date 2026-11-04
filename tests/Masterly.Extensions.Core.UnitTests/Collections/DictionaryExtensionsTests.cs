using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

internal sealed class Settings
{
    public string? Name { get; set; }

    public int Count { get; set; }

    public DayOfWeek Day { get; set; }

    public int? Optional { get; set; }

    public Guid Id { get; set; }

    public string ReadOnly { get; } = "fixed";
}

public sealed class DictionaryExtensionsTests
{
    [Fact]
    public void ToObject_WhenValuesNeedConversion_ShouldConvertToPropertyTypes()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["Name"] = "app",
            ["Count"] = "42",
            ["Day"] = "Monday",
            ["Optional"] = "7",
            ["Id"] = "7c9e6679-7425-40de-944b-e07fc1f90ae7",
        };

        // Act
        Settings result = source.ToObject<Settings>();

        // Assert
        result.Name.Should().Be("app");
        result.Count.Should().Be(42);
        result.Day.Should().Be(DayOfWeek.Monday);
        result.Optional.Should().Be(7);
        result.Id.Should().Be(new Guid("7c9e6679-7425-40de-944b-e07fc1f90ae7"));
    }

    [Fact]
    public void ToObject_WhenKeysMatchNoWritableProperty_ShouldIgnoreThem()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["Unknown"] = "x",
            ["ReadOnly"] = "changed",
            ["count"] = 5,
            ["Count"] = 3,
        };

        // Act
        Settings result = source.ToObject<Settings>();

        // Assert
        result.Count.Should().Be(3);
        result.ReadOnly.Should().Be("fixed");
    }

    [Fact]
    public void ToObject_WhenNullAssignedToNullableProperty_ShouldSetNull()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?> { ["Optional"] = null };

        // Act
        Settings result = source.ToObject<Settings>();

        // Assert
        result.Optional.Should().BeNull();
    }

    [Fact]
    public void ToObject_WhenNullAssignedToNonNullableValueProperty_ShouldThrowInvalidCastException()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?> { ["Count"] = null };

        // Act
        Action act = () => source.ToObject<Settings>();

        // Assert
        act.Should().Throw<InvalidCastException>();
    }

    [Fact]
    public void ToObject_WhenValueHasNoConversion_ShouldThrowInvalidCastException()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?> { ["Count"] = new object() };

        // Act
        Action act = () => source.ToObject<Settings>();

        // Assert
        act.Should().Throw<InvalidCastException>();
    }

    [Fact]
    public void ToObject_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, object?> source = null!;

        // Act
        Action act = () => source.ToObject<Settings>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToQueryString_WhenValuesContainReservedCharacters_ShouldPercentEncode()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?> { ["q"] = "a&b=c d" };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("q=a%26b%3Dc%20d");
    }

    [Fact]
    public void ToQueryString_WhenCultureUsesDecimalComma_ShouldFormatNumbersWithInvariantCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["price"] = 1.5m,
            ["ratio"] = 0.25,
            ["count"] = 1000,
        };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("price=1.5&ratio=0.25&count=1000");
    }

    [Fact]
    public void ToQueryString_WhenValueIsDateTime_ShouldUseIso8601RoundTripFormat()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["at"] = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("at=2024-01-02T03%3A04%3A05.0000000Z");
    }

    [Fact]
    public void ToQueryString_WhenValueIsDateTimeOffset_ShouldUseIso8601RoundTripFormat()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["at"] = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)),
        };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("at=2024-01-02T03%3A04%3A05.0000000%2B02%3A00");
    }

    [Fact]
    public void ToQueryString_WhenValuesAreBoolNullOrEnum_ShouldFormatThem()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["active"] = true,
            ["missing"] = null,
            ["day"] = DayOfWeek.Friday,
            ["my key"] = "v",
        };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("active=true&missing=&day=Friday&my%20key=v");
    }

    [Fact]
    public void ToQueryString_WhenDictionaryIsEmpty_ShouldReturnEmptyString()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?>();

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToQueryString_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, object?> source = null!;

        // Act
        Action act = () => source.ToQueryString();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void TryGetValueOfT_WhenValueHasRequestedType_ShouldReturnTrueAndValue()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?> { ["count"] = 5 };

        // Act
        bool found = source.TryGetValue("count", out int value);

        // Assert
        found.Should().BeTrue();
        value.Should().Be(5);
    }

    [Fact]
    public void TryGetValueOfT_WhenValueHasOtherType_ShouldReturnFalseAndDefault()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?> { ["count"] = "5" };

        // Act
        bool found = source.TryGetValue("count", out int value);

        // Assert
        found.Should().BeFalse();
        value.Should().Be(0);
    }

    [Fact]
    public void TryGetValueOfT_WhenKeyIsMissing_ShouldReturnFalseAndDefault()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?>();

        // Act
        bool found = source.TryGetValue("missing", out string? value);

        // Assert
        found.Should().BeFalse();
        value.Should().BeNull();
    }

    [Fact]
    public void TryGetValueOfT_WhenStoredValueIsNull_ShouldReturnFalse()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?> { ["name"] = null };

        // Act
        bool found = source.TryGetValue("name", out string? value);

        // Assert
        found.Should().BeFalse();
        value.Should().BeNull();
    }

    [Fact]
    public void TryGetValueOfT_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, object?> source = null!;

        // Act
        Action act = () => source.TryGetValue("a", out int _);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void TryGetValueOfT_WhenKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, object?> source = new Dictionary<string, object?>();

        // Act
        Action act = () => source.TryGetValue(null!, out int _);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void GetOrDefault_WhenDictionaryHasKey_ShouldReturnValue()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };

        // Act
        int result = source.GetOrDefault("a");

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public void GetOrDefault_WhenDictionaryLacksKey_ShouldReturnDefault()
    {
        // Arrange
        Dictionary<string, string> source = new Dictionary<string, string> { ["a"] = "x" };

        // Act
        string? result = source.GetOrDefault("b");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetOrDefault_WhenCalledThroughIDictionary_ShouldReturnValueOrDefault()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };

        // Act
        int found = source.GetOrDefault("a");
        int missing = source.GetOrDefault("b");

        // Assert
        found.Should().Be(1);
        missing.Should().Be(0);
    }

    [Fact]
    public void GetOrDefault_WhenCalledThroughIReadOnlyDictionary_ShouldReturnValueOrDefault()
    {
        // Arrange
        IReadOnlyDictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };

        // Act
        int found = source.GetOrDefault("a");
        int missing = source.GetOrDefault("b");

        // Assert
        found.Should().Be(1);
        missing.Should().Be(0);
    }

    [Fact]
    public void GetOrDefault_WhenCalledOnConcurrentDictionary_ShouldReturnValueOrDefault()
    {
        // Arrange
        ConcurrentDictionary<string, int> source = new ConcurrentDictionary<string, int>();
        source["a"] = 1;

        // Act
        int found = source.GetOrDefault("a");
        int missing = source.GetOrDefault("b");

        // Assert
        found.Should().Be(1);
        missing.Should().Be(0);
    }

    [Fact]
    public void GetOrDefault_WhenDictionaryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> source = null!;

        // Act
        Action act = () => source.GetOrDefault("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrDefault_WhenIDictionaryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = null!;

        // Act
        Action act = () => source.GetOrDefault("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrDefault_WhenIReadOnlyDictionaryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IReadOnlyDictionary<string, int> source = null!;

        // Act
        Action act = () => source.GetOrDefault("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrDefault_WhenConcurrentDictionaryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ConcurrentDictionary<string, int> source = null!;

        // Act
        Action act = () => source.GetOrDefault("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrDefault_WhenKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int>();

        // Act
        Action act = () => source.GetOrDefault(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void GetOrDefault_WhenKeyIsNullOnIDictionary_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int>();

        // Act
        Action act = () => source.GetOrDefault(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void GetOrAdd_WhenKeyIsMissing_ShouldCreateFromKeyStoreAndReturn()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int>();

        // Act
        int result = source.GetOrAdd("abc", key => key.Length);

        // Assert
        result.Should().Be(3);
        source.Should().Contain("abc", 3);
    }

    [Fact]
    public void GetOrAdd_WhenKeyExists_ShouldReturnExistingWithoutCallingFactory()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int> { ["abc"] = 10 };
        int factoryCalls = 0;

        // Act
        int result = source.GetOrAdd("abc", _ => ++factoryCalls);

        // Assert
        result.Should().Be(10);
        factoryCalls.Should().Be(0);
    }

    [Fact]
    public void GetOrAdd_WhenParameterlessFactoryGiven_ShouldCreateStoreAndReturn()
    {
        // Arrange
        Dictionary<string, List<int>> source = new Dictionary<string, List<int>>();

        // Act
        List<int> first = source.GetOrAdd("k", () => new List<int>());
        List<int> second = source.GetOrAdd("k", () => new List<int>());

        // Assert
        second.Should().BeSameAs(first);
        source.Should().ContainKey("k");
    }

    [Fact]
    public void GetOrAdd_WhenKeyFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int>();

        // Act
        Action act = () => source.GetOrAdd("k", (Func<string, int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("factory");
    }

    [Fact]
    public void GetOrAdd_WhenParameterlessFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int>();

        // Act
        Action act = () => source.GetOrAdd("k", (Func<int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("factory");
    }

    [Fact]
    public void GetOrAdd_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = null!;

        // Act
        Action act = () => source.GetOrAdd("k", () => 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrAdd_WhenKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int>();

        // Act
        Action act = () => source.GetOrAdd(null!, () => 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void GetOrAdd_WhenConcurrentDictionaryLacksKey_ShouldCreateStoreAndReturn()
    {
        // Arrange
        ConcurrentDictionary<string, int> source = new ConcurrentDictionary<string, int>();

        // Act
        int created = source.GetOrAdd("k", () => 7);
        int existing = source.GetOrAdd("k", () => 99);

        // Assert
        created.Should().Be(7);
        existing.Should().Be(7);
        source.Should().ContainSingle();
    }

    [Fact]
    public void GetOrAdd_WhenConcurrentFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ConcurrentDictionary<string, int> source = new ConcurrentDictionary<string, int>();

        // Act
        Action act = () => source.GetOrAdd("k", (Func<int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("factory");
    }

    [Fact]
    public void GetOrAdd_WhenConcurrentDictionaryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ConcurrentDictionary<string, int> source = null!;

        // Act
        Action act = () => source.GetOrAdd("k", () => 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrAdd_WhenConcurrentKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ConcurrentDictionary<string, int> source = new ConcurrentDictionary<string, int>();

        // Act
        Action act = () => source.GetOrAdd(null!, () => 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }
}
