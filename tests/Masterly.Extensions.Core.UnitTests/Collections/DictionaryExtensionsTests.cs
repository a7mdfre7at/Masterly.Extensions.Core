using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

/// <summary>A value that is not <see cref="IFormattable"/> and formats itself with the current culture.</summary>
internal sealed class CultureSensitiveAmount
{
    private readonly decimal _amount;

    public CultureSensitiveAmount(decimal amount)
    {
        _amount = amount;
    }

    public override string ToString()
    {
        return _amount.ToString(CultureInfo.CurrentCulture);
    }
}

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
    public void ToQueryString_WhenValueIsDateOnly_ShouldUseIso8601Date()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?> { ["d"] = new DateOnly(2026, 11, 4) };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("d=2026-11-04");
    }

    [Fact]
    public void ToQueryString_WhenValueIsTimeOnly_ShouldKeepSecondsAndFraction()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?> { ["t"] = new TimeOnly(14, 30, 45, 123) };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("t=14%3A30%3A45.123");
    }

    [Fact]
    public void ToQueryString_WhenTimeOnlyHasNoSecondsOrFraction_ShouldWriteZeroSecondsWithoutFraction()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?> { ["t"] = new TimeOnly(14, 30) };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("t=14%3A30%3A00");
    }

    [Fact]
    public void ToQueryString_WhenValueIsACollection_ShouldRepeatTheKeyAndSkipNullItems()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["ids"] = new int?[] { 1, null, 2 },
        };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("ids=1&ids=2");
    }

    [Fact]
    public void ToQueryString_WhenCollectionValueContainsACollection_ShouldThrowArgumentExceptionNamingTheKey()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["matrix"] = new List<int[]> { new[] { 1, 2 } },
        };

        // Act
        Action act = () => source.ToQueryString();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source").WithMessage("*'matrix'*");
    }

    [Fact]
    public void ToQueryString_WhenCollectionValueContainsStrings_ShouldNotTreatThemAsNestedCollections()
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["tags"] = new List<string> { "a b", "c" },
        };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("tags=a%20b&tags=c");
    }

    [Fact]
    public void ToQueryString_WhenValueIsNotFormattable_ShouldUseItsToStringInTheCurrentCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");
        Dictionary<string, object?> source = new Dictionary<string, object?>
        {
            ["amount"] = new CultureSensitiveAmount(1.5m),
        };

        // Act
        string result = source.ToQueryString();

        // Assert
        result.Should().Be("amount=1%2C5");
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

    [Fact]
    public void Merge_WhenKeyExistsInBoth_ShouldKeepTheOtherValue()
    {
        // Arrange
        Dictionary<string, string> defaults = new Dictionary<string, string> { ["theme"] = "light", ["lang"] = "en" };
        Dictionary<string, string> user = new Dictionary<string, string> { ["theme"] = "dark", ["font"] = "mono" };

        // Act
        Dictionary<string, string> merged = defaults.Merge(user);

        // Assert
        merged.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["theme"] = "dark",
            ["lang"] = "en",
            ["font"] = "mono",
        });
    }

    [Fact]
    public void Merge_WhenCalled_ShouldLeaveBothInputsUnchanged()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };
        Dictionary<string, int> other = new Dictionary<string, int> { ["a"] = 2, ["b"] = 3 };

        // Act
        Dictionary<string, int> merged = source.Merge(other);

        // Assert
        merged.Should().NotBeSameAs(source).And.NotBeSameAs(other);
        source.Should().BeEquivalentTo(new Dictionary<string, int> { ["a"] = 1 });
        other.Should().BeEquivalentTo(new Dictionary<string, int> { ["a"] = 2, ["b"] = 3 });
    }

    [Fact]
    public void Merge_WhenBothAreEmpty_ShouldReturnAnEmptyDictionary()
    {
        // Act
        Dictionary<string, int> merged = new Dictionary<string, int>().Merge(new Dictionary<string, int>());

        // Assert
        merged.Should().BeEmpty();
    }

    [Fact]
    public void MergeWithResolver_WhenKeyExistsInBoth_ShouldUseTheResolverResult()
    {
        // Arrange
        Dictionary<string, int> stockA = new Dictionary<string, int> { ["apple"] = 3, ["pear"] = 1 };
        Dictionary<string, int> stockB = new Dictionary<string, int> { ["apple"] = 4, ["plum"] = 2 };

        // Act
        Dictionary<string, int> merged = stockA.Merge(stockB, (sku, existing, incoming) => existing + incoming);

        // Assert
        merged.Should().BeEquivalentTo(new Dictionary<string, int> { ["apple"] = 7, ["pear"] = 1, ["plum"] = 2 });
    }

    [Fact]
    public void MergeWithResolver_WhenKeyExistsInBoth_ShouldPassKeyExistingAndIncomingValues()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["k"] = 1 };
        Dictionary<string, int> other = new Dictionary<string, int> { ["k"] = 2, ["only"] = 5 };
        List<(string Key, int Existing, int Incoming)> calls = new List<(string Key, int Existing, int Incoming)>();

        // Act
        source.Merge(other, (key, existing, incoming) =>
        {
            calls.Add((key, existing, incoming));
            return existing;
        });

        // Assert
        calls.Should().Equal(("k", 1, 2));
    }

    [Fact]
    public void Merge_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> source = null!;

        // Act
        Action act = () => source.Merge(new Dictionary<string, int>());

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Merge_WhenOtherIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new Dictionary<string, int>().Merge(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("other");
    }

    [Fact]
    public void MergeWithResolver_WhenResolverIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new Dictionary<string, int>().Merge(new Dictionary<string, int>(), null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("resolveConflict");
    }

    [Fact]
    public void Invert_WhenValuesAreUnique_ShouldSwapKeysAndValues()
    {
        // Arrange
        Dictionary<string, string> countries = new Dictionary<string, string> { ["JO"] = "Jordan", ["EG"] = "Egypt" };

        // Act
        Dictionary<string, string> inverted = countries.Invert();

        // Assert
        inverted.Should().BeEquivalentTo(new Dictionary<string, string> { ["Jordan"] = "JO", ["Egypt"] = "EG" });
    }

    [Fact]
    public void Invert_WhenSourceIsEmpty_ShouldReturnAnEmptyDictionary()
    {
        // Act
        Dictionary<int, string> inverted = new Dictionary<string, int>().Invert();

        // Assert
        inverted.Should().BeEmpty();
    }

    [Fact]
    public void Invert_WhenTwoKeysShareAValue_ShouldThrowArgumentException()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1, ["b"] = 1 };

        // Act
        Action act = () => source.Invert();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void Invert_WhenAValueIsNull_ShouldThrowArgumentException()
    {
        // Arrange
        // '!' is deliberate: the test feeds a null value that the signature does not expect.
        Dictionary<string, object> source = new Dictionary<string, object> { ["a"] = null! };

        // Act
        Action act = () => source.Invert();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void Invert_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> source = null!;

        // Act
        Action act = () => source.Invert();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }
}
