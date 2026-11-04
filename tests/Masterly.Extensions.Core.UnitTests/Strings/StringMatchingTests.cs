using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringMatchingTests
{
    [Theory]
    [InlineData("report-2024.csv", "report-*.csv", true)]
    [InlineData("report.csv", "report-*.csv", false)]
    [InlineData("report-.csv", "report-*.csv", true)]
    [InlineData("abc", "a?c", true)]
    [InlineData("ac", "a?c", false)]
    [InlineData("abc", "*", true)]
    [InlineData("", "*", true)]
    [InlineData("", "", true)]
    [InlineData("a", "", false)]
    [InlineData("", "?", false)]
    [InlineData("abcabc", "*abc", true)]
    [InlineData("abcabd", "*abc", false)]
    [InlineData("aaab", "*a*b", true)]
    [InlineData("a*b", "a*b", true)]
    [InlineData("xyz", "**x**y**z**", true)]
    [InlineData("Report.CSV", "*.csv", false)]
    public void MatchesWildcard_WhenCalled_ShouldMatchTheWholeText(string text, string pattern, bool expected)
    {
        // Act
        bool result = text.MatchesWildcard(pattern);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MatchesWildcard_WhenIgnoreCase_ShouldMatchRegardlessOfCase()
    {
        // Act
        bool result = "Report.CSV".MatchesWildcard("*.csv", ignoreCase: true);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MatchesWildcard_WhenInputIsHostile_ShouldFinishQuickly()
    {
        // Arrange
        string text = new string('a', 10_000);
        string pattern = string.Concat(new string('*', 50), "b");

        // Act
        bool result = text.MatchesWildcard(pattern);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void MatchesWildcard_WhenTextIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? text = null;

        // Act
        bool result = text.MatchesWildcard("*");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void MatchesWildcard_WhenPatternIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".MatchesWildcard(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("pattern");
    }

    [Theory]
    [InlineData("banana", "ana", 1)]
    [InlineData("banana", "a", 3)]
    [InlineData("banana", "x", 0)]
    [InlineData("", "a", 0)]
    [InlineData("aaaa", "aa", 2)]
    public void CountOccurrences_WhenCalled_ShouldCountNonOverlappingMatches(string text, string value, int expected)
    {
        // Act
        int result = text.CountOccurrences(value);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void CountOccurrences_WhenComparisonIgnoresCase_ShouldCountAllCasings()
    {
        // Act
        int result = "Aa aA".CountOccurrences("aa", StringComparison.OrdinalIgnoreCase);

        // Assert
        result.Should().Be(2);
    }

    [Fact]
    public void CountOccurrences_WhenValueIsAChar_ShouldCountIt()
    {
        // Act
        int result = "a,b,c".CountOccurrences(',');

        // Assert
        result.Should().Be(2);
    }

    [Fact]
    public void CountOccurrences_WhenTextIsNull_ShouldReturnZero()
    {
        // Arrange
        string? text = null;

        // Act
        int stringResult = text.CountOccurrences("a");
        int charResult = text.CountOccurrences('a');

        // Assert
        stringResult.Should().Be(0);
        charResult.Should().Be(0);
    }

    [Fact]
    public void CountOccurrences_WhenValueIsEmpty_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => "abc".CountOccurrences(string.Empty);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("value");
    }

    [Fact]
    public void CountOccurrences_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".CountOccurrences((string)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Theory]
    [InlineData("interstellar", "internet", "inter")]
    [InlineData("abc", "abc", "abc")]
    [InlineData("abc", "xyz", "")]
    [InlineData("", "abc", "")]
    [InlineData("ab", "abc", "ab")]
    public void CommonPrefix_WhenCalled_ShouldReturnTheSharedStart(string text, string other, string expected)
    {
        // Act
        string result = text.CommonPrefix(other);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("walking", "talking", "alking")]
    [InlineData("abc", "abc", "abc")]
    [InlineData("abc", "xyz", "")]
    [InlineData("abc", "", "")]
    [InlineData("bc", "abc", "bc")]
    public void CommonSuffix_WhenCalled_ShouldReturnTheSharedEnd(string text, string other, string expected)
    {
        // Act
        string result = text.CommonSuffix(other);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void CommonPrefix_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.CommonPrefix("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Fact]
    public void CommonSuffix_WhenOtherIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".CommonSuffix(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("other");
    }

    [Theory]
    [InlineData("Dormitory", "dirty room", true)]
    [InlineData("listen", "silent", true)]
    [InlineData("A gentleman", "Elegant man!", true)]
    [InlineData("abc", "abd", false)]
    [InlineData("abc", "abcc", false)]
    [InlineData("", "", true)]
    [InlineData("!!!", "???", true)]
    public void IsAnagramOf_WhenCalled_ShouldCompareLettersAndDigitsIgnoringCase(
        string text,
        string other,
        bool expected)
    {
        // Act
        bool result = text.IsAnagramOf(other);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsAnagramOf_WhenTextIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? text = null;

        // Act
        bool result = text.IsAnagramOf("a");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsAnagramOf_WhenOtherIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".IsAnagramOf(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("other");
    }
}
