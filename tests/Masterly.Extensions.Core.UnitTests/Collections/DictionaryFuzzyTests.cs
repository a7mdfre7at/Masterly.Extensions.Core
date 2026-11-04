using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class DictionaryFuzzyTests
{
    [Fact]
    public void GetClosestKey_WhenKeyHasATypo_ShouldReturnTheClosestKey()
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        string? result = settings.GetClosestKey("tmeout");

        // Assert
        result.Should().Be("timeout");
    }

    [Fact]
    public void GetClosestKey_WhenKeyExists_ShouldReturnItWithoutScoring()
    {
        // Arrange
        Dictionary<string, int> settings = new Dictionary<string, int> { ["retries"] = 3, ["retry"] = 1 };

        // Act
        string? result = settings.GetClosestKey("retry");

        // Assert
        result.Should().Be("retry");
    }

    [Fact]
    public void GetClosestKey_WhenDictionaryIgnoresCase_ShouldHonourItsComparerForTheExactKey()
    {
        // Arrange
        Dictionary<string, int> settings = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Timeout"] = 30,
        };

        // Act
        string? result = settings.GetClosestKey("TIMEOUT");

        // Assert
        result.Should().Be("TIMEOUT");
    }

    [Fact]
    public void GetClosestKey_WhenNothingIsCloseEnough_ShouldReturnNull()
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        string? result = settings.GetClosestKey("zzzzzzzz");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetClosestKey_WhenSourceIsEmpty_ShouldReturnNull()
    {
        // Arrange
        Dictionary<string, int> settings = new Dictionary<string, int>();

        // Act
        string? result = settings.GetClosestKey("timeout");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetClosestKey_WhenSourceIsAListOfPairs_ShouldBindAndScoreTheKeys()
    {
        // Arrange
        List<KeyValuePair<string, int>> pairs = new List<KeyValuePair<string, int>>
        {
            new KeyValuePair<string, int>("timeout", 30),
            new KeyValuePair<string, int>("retries", 3),
        };

        // Act
        string? result = pairs.GetClosestKey("retrys");

        // Assert
        result.Should().Be("retries");
    }

    [Fact]
    public void GetClosestKey_WhenSourceIsReadOnlyDictionary_ShouldBindWithoutAmbiguity()
    {
        // Arrange
        IReadOnlyDictionary<string, int> settings = new ReadOnlyDictionary<string, int>(CreateSettings());

        // Act
        string? exact = settings.GetClosestKey("timeout");
        string? fuzzy = settings.GetClosestKey("retrys");

        // Assert
        exact.Should().Be("timeout");
        fuzzy.Should().Be("retries");
    }

    [Fact]
    public void GetClosestKey_WhenMinSimilarityIsStrict_ShouldRejectALooseMatch()
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        string? loose = settings.GetClosestKey("tmout", 0.5);
        string? strict = settings.GetClosestKey("tmout", 0.9);

        // Assert
        loose.Should().Be("timeout");
        strict.Should().BeNull();
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void GetClosestKey_WhenMinSimilarityIsOutOfRange_ShouldThrowArgumentOutOfRangeException(double minSimilarity)
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        Action act = () => settings.GetClosestKey("timeout", minSimilarity);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("minSimilarity");
    }

    [Fact]
    public void GetClosestKey_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> settings = null!;

        // Act
        Action act = () => settings.GetClosestKey("timeout");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetClosestKey_WhenKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        Action act = () => settings.GetClosestKey(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void GetClosest_WhenKeyHasATypo_ShouldReturnTheValueUnderTheClosestKey()
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        int result = settings.GetClosest("tmeout");

        // Assert
        result.Should().Be(30);
    }

    [Fact]
    public void GetClosest_WhenKeyExists_ShouldReturnItsValue()
    {
        // Arrange
        Dictionary<string, string> headers = new Dictionary<string, string>
        {
            ["Content-Type"] = "text/plain",
            ["Content-Length"] = "12",
        };

        // Act
        string? result = headers.GetClosest("Content-Length");

        // Assert
        result.Should().Be("12");
    }

    [Fact]
    public void GetClosest_WhenNothingIsCloseEnough_ShouldReturnDefault()
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        int result = settings.GetClosest("zzzzzzzz");

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public void GetClosest_WhenMinSimilarityIsStrict_ShouldReturnDefaultForALooseMatch()
    {
        // Arrange
        Dictionary<string, string> settings = new Dictionary<string, string> { ["timeout"] = "30s" };

        // Act
        string? loose = settings.GetClosest("tmout", 0.5);
        string? strict = settings.GetClosest("tmout", 0.9);

        // Assert
        loose.Should().Be("30s");
        strict.Should().BeNull();
    }

    [Fact]
    public void GetClosest_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> settings = null!;

        // Act
        Action act = () => settings.GetClosest("timeout");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetClosest_WhenKeyIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Dictionary<string, int> settings = CreateSettings();

        // Act
        Action act = () => settings.GetClosest(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("key");
    }

    [Fact]
    public void GetClosestKey_WhenAListOfPairsHasANullKey_ShouldSkipIt()
    {
        // Arrange
        List<KeyValuePair<string, int>> pairs = new List<KeyValuePair<string, int>>
        {
            new KeyValuePair<string, int>(null!, 1),
            new KeyValuePair<string, int>("timeout", 30),
        };

        // Act
        string? result = pairs.GetClosestKey("tmeout");

        // Assert
        result.Should().Be("timeout");
    }

    [Fact]
    public void GetClosest_WhenAListOfPairsHoldsTheExactKey_ShouldReturnItsValueWithoutScoring()
    {
        // Arrange: "timeouts" also scores close to "timeout", but the exact key wins.
        List<KeyValuePair<string, int>> pairs = new List<KeyValuePair<string, int>>
        {
            new KeyValuePair<string, int>("timeouts", 1),
            new KeyValuePair<string, int>("timeout", 30),
        };

        // Act
        int result = pairs.GetClosest("timeout");

        // Assert
        result.Should().Be(30);
    }

    [Fact]
    public void GetClosestKey_WhenSourceIsOnlyAReadOnlyDictionary_ShouldHonourItsLookupForTheExactKey()
    {
        // Arrange
        IReadOnlyDictionary<string, int> settings = new LookupOnlyDictionary(
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Timeout"] = 30 });

        // Act
        string? exact = settings.GetClosestKey("TIMEOUT");
        int value = settings.GetClosest("TIMEOUT");

        // Assert
        exact.Should().Be("TIMEOUT");
        value.Should().Be(30);
    }

    private static Dictionary<string, int> CreateSettings()
    {
        return new Dictionary<string, int>
        {
            ["timeout"] = 30,
            ["retries"] = 3,
            ["port"] = 8080,
        };
    }

    // Implements IReadOnlyDictionary<,> but not IDictionary<,> (ReadOnlyDictionary<,> implements both).
    private sealed class LookupOnlyDictionary : IReadOnlyDictionary<string, int>
    {
        private readonly Dictionary<string, int> _inner;

        public LookupOnlyDictionary(Dictionary<string, int> inner)
        {
            _inner = inner;
        }

        public int Count => _inner.Count;

        public IEnumerable<string> Keys => _inner.Keys;

        public IEnumerable<int> Values => _inner.Values;

        public int this[string key] => _inner[key];

        public bool ContainsKey(string key)
        {
            return _inner.ContainsKey(key);
        }

        public bool TryGetValue(string key, out int value)
        {
            return _inner.TryGetValue(key, out value);
        }

        public IEnumerator<KeyValuePair<string, int>> GetEnumerator()
        {
            return _inner.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
