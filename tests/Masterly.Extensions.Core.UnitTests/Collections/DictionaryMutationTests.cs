using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class DictionaryMutationTests
{
    [Fact]
    public void GetOrDefault_WithDefaultValue_WhenKeyExists_ShouldReturnStoredValue()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };

        // Act
        int result = source.GetOrDefault("a", 99);

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public void GetOrDefault_WithDefaultValue_WhenKeyIsMissing_ShouldReturnGivenDefault()
    {
        // Arrange
        Dictionary<string, string> source = new Dictionary<string, string>();

        // Act
        string result = source.GetOrDefault("theme", "light");

        // Assert
        result.Should().Be("light");
    }

    [Fact]
    public void GetOrDefault_WithDefaultValue_WhenCalledThroughIDictionary_ShouldReturnValueOrDefault()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };

        // Act & Assert
        source.GetOrDefault("a", 5).Should().Be(1);
        source.GetOrDefault("b", 5).Should().Be(5);
    }

    [Fact]
    public void GetOrDefault_WithDefaultValue_WhenCalledThroughIReadOnlyDictionary_ShouldReturnValueOrDefault()
    {
        // Arrange
        IReadOnlyDictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };

        // Act & Assert
        source.GetOrDefault("a", 5).Should().Be(1);
        source.GetOrDefault("b", 5).Should().Be(5);
    }

    [Fact]
    public void GetOrDefault_WithDefaultValue_WhenCalledOnConcurrentDictionary_ShouldReturnValueOrDefault()
    {
        // Arrange
        ConcurrentDictionary<string, int> source = new ConcurrentDictionary<string, int>();
        source["a"] = 1;

        // Act & Assert
        source.GetOrDefault("a", 5).Should().Be(1);
        source.GetOrDefault("b", 5).Should().Be(5);
    }

    [Fact]
    public void GetOrDefault_WithDefaultValue_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> source = null!;

        // Act
        Action act = () => source.GetOrDefault("a", 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrDefault_WithDefaultValue_WhenKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = new Dictionary<string, int>();

        // Act
        Action act = () => source.GetOrDefault(null!, 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void Increment_WhenKeyIsMissing_ShouldStartFromZeroAndReturnOne()
    {
        // Arrange
        Dictionary<string, int> hits = new Dictionary<string, int>();

        // Act
        int result = hits.Increment("/home");

        // Assert
        result.Should().Be(1);
        hits["/home"].Should().Be(1);
    }

    [Fact]
    public void Increment_WhenKeyExists_ShouldAddOneAndReturnNewCount()
    {
        // Arrange
        Dictionary<string, int> hits = new Dictionary<string, int> { ["/home"] = 4 };

        // Act
        int result = hits.Increment("/home");

        // Assert
        result.Should().Be(5);
        hits["/home"].Should().Be(5);
    }

    [Theory]
    [InlineData(0, 3, 3)]
    [InlineData(10, -4, 6)]
    public void Increment_WithAmount_ShouldAddTheAmount(int start, int by, int expected)
    {
        // Arrange
        Dictionary<string, int> totals = new Dictionary<string, int> { ["sku"] = start };

        // Act
        int result = totals.Increment("sku", by);

        // Assert
        result.Should().Be(expected);
        totals["sku"].Should().Be(expected);
    }

    [Fact]
    public void Increment_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = null!;

        // Act
        Action act = () => source.Increment("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Increment_WhenKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int>();

        // Act
        Action act = () => source.Increment(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void RemoveWhere_WhenEntriesMatch_ShouldRemoveThemAndReturnTheCount()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2, ["c"] = 3 };

        // Act
        int removed = source.RemoveWhere((key, value) => value % 2 == 1);

        // Assert
        removed.Should().Be(2);
        source.Should().Equal(new Dictionary<string, int> { ["b"] = 2 });
    }

    [Fact]
    public void RemoveWhere_WhenPredicateUsesTheKey_ShouldRemoveByKey()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["tmp-1"] = 1, ["keep"] = 2 };

        // Act
        int removed = source.RemoveWhere((key, _) => key.StartsWith("tmp-", StringComparison.Ordinal));

        // Assert
        removed.Should().Be(1);
        source.Keys.Should().Equal("keep");
    }

    [Fact]
    public void RemoveWhere_WhenNothingMatches_ShouldReturnZeroAndLeaveTheDictionary()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };

        // Act
        int removed = source.RemoveWhere((_, _) => false);

        // Assert
        removed.Should().Be(0);
        source.Should().HaveCount(1);
    }

    [Fact]
    public void RemoveWhere_WhenDictionaryIsEmpty_ShouldReturnZero()
    {
        // Act
        int removed = new Dictionary<int, int>().RemoveWhere((_, _) => true);

        // Assert
        removed.Should().Be(0);
    }

    [Fact]
    public void RemoveWhere_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = null!;

        // Act
        Action act = () => source.RemoveWhere((_, _) => true);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void RemoveWhere_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<string, int, bool> predicate = null!;

        // Act
        Action act = () => new Dictionary<string, int>().RemoveWhere(predicate);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void AddOrUpdate_WhenKeyIsMissing_ShouldStoreAndReturnAddValue()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int>();

        // Act
        int result = source.AddOrUpdate("a", 1, (key, existing) => existing + 100);

        // Assert
        result.Should().Be(1);
        source["a"].Should().Be(1);
    }

    [Fact]
    public void AddOrUpdate_WhenKeyExists_ShouldStoreAndReturnTheFactoryResult()
    {
        // Arrange
        Dictionary<string, int> source = new Dictionary<string, int> { ["a"] = 1 };
        string? seenKey = null;

        // Act
        int result = source.AddOrUpdate("a", 50, (key, existing) =>
        {
            seenKey = key;
            return existing + 100;
        });

        // Assert
        result.Should().Be(101);
        source["a"].Should().Be(101);
        seenKey.Should().Be("a");
    }

    [Fact]
    public void AddOrUpdate_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> source = null!;

        // Act
        Action act = () => source.AddOrUpdate("a", 1, (_, existing) => existing);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void AddOrUpdate_WhenFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<string, int, int> updateValueFactory = null!;

        // Act
        Action act = () => new Dictionary<string, int>().AddOrUpdate("a", 1, updateValueFactory);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("updateValueFactory");
    }
}
