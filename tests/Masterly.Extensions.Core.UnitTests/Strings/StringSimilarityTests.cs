using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringSimilarityTests
{
    [Theory]
    [InlineData("kitten", "sitting", 3)]
    [InlineData("sitting", "kitten", 3)]
    [InlineData("same", "same", 0)]
    [InlineData("", "abc", 3)]
    [InlineData("abc", "", 3)]
    [InlineData("", "", 0)]
    [InlineData("flaw", "lawn", 2)]
    [InlineData("ABC", "abc", 3)]
    public void LevenshteinDistance_WhenCaseSensitive_ShouldCountEdits(string str, string other, int expected)
    {
        // Act
        int result = str.LevenshteinDistance(other);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void LevenshteinDistance_WhenIgnoringCase_ShouldTreatCaseDifferencesAsEqual()
    {
        // Act
        int result = "ABC".LevenshteinDistance("abd", ignoreCase: true);

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public void LevenshteinDistance_WhenFirstIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.LevenshteinDistance("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Fact]
    public void LevenshteinDistance_WhenOtherIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".LevenshteinDistance(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("other");
    }

    [Theory]
    [InlineData("color", "colour", 0.8333)]
    [InlineData("same", "same", 1.0)]
    [InlineData("", "", 1.0)]
    [InlineData("abc", "xyz", 0.0)]
    [InlineData("abc", "", 0.0)]
    public void Similarity_WhenCalled_ShouldScoreBetweenZeroAndOne(string str, string other, double expected)
    {
        // Act
        double result = str.Similarity(other);

        // Assert
        result.Should().BeApproximately(expected, 0.0001);
    }

    [Fact]
    public void Similarity_WhenIgnoringCase_ShouldScoreDifferentCaseAsIdentical()
    {
        // Act
        double result = "HELLO".Similarity("hello", ignoreCase: true);

        // Assert
        result.Should().Be(1.0);
    }

    [Fact]
    public void Similarity_WhenFirstIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.Similarity("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Fact]
    public void Similarity_WhenOtherIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".Similarity(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("other");
    }
}
