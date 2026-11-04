using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringPredicateTests
{
    [Theory]
    [InlineData("Hello World", "WORLD", true)]
    [InlineData("Hello World", "lo w", true)]
    [InlineData("Hello World", "planet", false)]
    [InlineData("Hello", "", true)]
    public void ContainsIgnoreCase_WhenCalledWithSingleValue_ShouldIgnoreCase(string str, string toCheck, bool expected)
    {
        // Act
        bool result = str.ContainsIgnoreCase(toCheck);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ContainsIgnoreCase_WhenReceiverIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? str = null;

        // Act
        bool result = str.ContainsIgnoreCase("a");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ContainsIgnoreCase_WhenValueToCheckIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".ContainsIgnoreCase((string)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ContainsIgnoreCase_WhenValueToCheckIsNull_ShouldReportToCheckParameterName()
    {
        // Act
        Action act = () => "abc".ContainsIgnoreCase((string)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("toCheck");
    }

    [Fact]
    public void ContainsIgnoreCase_WhenReceiverIsNullAndValueIsNull_ShouldStillThrowArgumentNullException()
    {
        // Arrange
        string? str = null;

        // Act
        Action act = () => str.ContainsIgnoreCase((string)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("Hello World", true)]
    [InlineData("Goodbye", false)]
    public void ContainsIgnoreCase_WhenCalledWithSeveralValues_ShouldMatchAny(string str, bool expected)
    {
        // Act
        bool result = str.ContainsIgnoreCase("planet", "WORLD");

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ContainsIgnoreCase_WhenArrayIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".ContainsIgnoreCase((string[])null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

#pragma warning disable CS0618 // The obsolete overloads must keep working.
    [Fact]
    public void ContainsIgnoreCase_WhenObsoleteComparisonOverloadUsedWithSingleValue_ShouldUseComparison()
    {
        // Act
        bool caseSensitive = "Hello".ContainsIgnoreCase(StringComparison.Ordinal, "hello");
        bool caseInsensitive = "Hello".ContainsIgnoreCase(StringComparison.OrdinalIgnoreCase, "hello");

        // Assert
        caseSensitive.Should().BeFalse();
        caseInsensitive.Should().BeTrue();
    }

    [Fact]
    public void ContainsIgnoreCase_WhenObsoleteComparisonOverloadUsedWithSeveralValues_ShouldMatchAny()
    {
        // Act
        bool result = "Hello".ContainsIgnoreCase(StringComparison.Ordinal, "x", "ell");

        // Assert
        result.Should().BeTrue();
    }
#pragma warning restore CS0618

    [Theory]
    [InlineData("abc", true)]
    [InlineData("xyz", false)]
    public void Contains_WhenCalledWithSeveralValues_ShouldMatchAnyCaseSensitively(string str, bool expected)
    {
        // Act
        bool result = str.Contains("q", "b");

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Contains_WhenCaseDiffers_ShouldReturnFalse()
    {
        // Act
        bool result = "abc".Contains("q", "B");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Contains_WhenReceiverIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? str = null;

        // Act
        bool result = str.Contains("a", "b");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Contains_WhenAnItemIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".Contains("a", null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ContainsAny_WhenComparisonIgnoresCase_ShouldMatch()
    {
        // Act
        bool result = "ABC".ContainsAny(StringComparison.OrdinalIgnoreCase, "x", "b");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ContainsAny_WhenComparisonIsOrdinalAndCaseDiffers_ShouldReturnFalse()
    {
        // Act
        bool result = "ABC".ContainsAny(StringComparison.Ordinal, "b");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ContainsAny_WhenReceiverIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? str = null;

        // Act
        bool result = str.ContainsAny(StringComparison.Ordinal, "a");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ContainsAny_WhenValuesAreNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".ContainsAny(StringComparison.Ordinal, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("abc", "ABC", true)]
    [InlineData("abc", "abd", false)]
    [InlineData(null, null, true)]
    [InlineData(null, "a", false)]
    [InlineData("a", null, false)]
    public void EqualsIgnoreCase_WhenCalled_ShouldCompareIgnoringCase(string? str, string? toCheck, bool expected)
    {
        // Act
        bool result = str.EqualsIgnoreCase(toCheck);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("SGVsbG8=", true)]
    [InlineData("SGVsbG8h", true)]
    [InlineData("SGVsbG8", false)]
    [InlineData("SGVs\nbG8", false)]
    [InlineData("SGVs bG8", false)]
    [InlineData("!!!!", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsBase64_WhenCalled_ShouldDetectValidBase64(string? value, bool expected)
    {
        // Act
        bool result = value.IsBase64();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("xbc", false)]
    public void StartsWith_WhenCalledWithSeveralValues_ShouldMatchAnyPrefix(string str, bool expected)
    {
        // Act
        bool result = str.StartsWith("q", "a");

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void StartsWith_WhenCaseDiffers_ShouldReturnFalse()
    {
        // Act
        bool result = "abc".StartsWith("q", "A");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void StartsWith_WhenReceiverIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? str = null;

        // Act
        bool result = str.StartsWith("a", "b");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void StartsWith_WhenAnItemIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".StartsWith("a", null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("Hello", "HE", true)]
    [InlineData("Hello", "lo", false)]
    public void StartsWithIgnoreCase_WhenCalledWithSingleValue_ShouldIgnoreCase(
        string str,
        string toCheck,
        bool expected)
    {
        // Act
        bool result = str.StartsWithIgnoreCase(toCheck);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void StartsWithIgnoreCase_WhenCalledWithSeveralValues_ShouldMatchAny()
    {
        // Act
        bool result = "Hello".StartsWithIgnoreCase("x", "hEL");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void StartsWithIgnoreCase_WhenReceiverIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? str = null;

        // Act
        bool result = str.StartsWithIgnoreCase("a");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void StartsWithIgnoreCase_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".StartsWithIgnoreCase((string)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("abx", false)]
    public void EndsWith_WhenCalledWithSeveralValues_ShouldMatchAnySuffix(string str, bool expected)
    {
        // Act
        bool result = str.EndsWith("q", "bc");

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void EndsWith_WhenReceiverIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? str = null;

        // Act
        bool result = str.EndsWith("a", "b");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EndsWith_WhenAnItemIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".EndsWith("a", null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("Hello", "LO", true)]
    [InlineData("Hello", "he", false)]
    public void EndsWithIgnoreCase_WhenCalledWithSingleValue_ShouldIgnoreCase(string str, string toCheck, bool expected)
    {
        // Act
        bool result = str.EndsWithIgnoreCase(toCheck);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void EndsWithIgnoreCase_WhenCalledWithSeveralValues_ShouldMatchAny()
    {
        // Act
        bool result = "Hello".EndsWithIgnoreCase("x", "LLO");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void EndsWithIgnoreCase_WhenReceiverIsNull_ShouldReturnFalse()
    {
        // Arrange
        string? str = null;

        // Act
        bool result = str.EndsWithIgnoreCase("a");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EndsWithIgnoreCase_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".EndsWithIgnoreCase((string)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData(" ", false)]
    [InlineData("a", false)]
    public void IsNullOrEmpty_WhenCalled_ShouldMatchStringIsNullOrEmpty(string? str, bool expected)
    {
        // Act
        bool result = str.IsNullOrEmpty();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData(" \t\n", true)]
    [InlineData(" a ", false)]
    public void IsNullOrWhiteSpace_WhenCalled_ShouldMatchStringIsNullOrWhiteSpace(string? str, bool expected)
    {
        // Act
        bool result = str.IsNullOrWhiteSpace();

        // Assert
        result.Should().Be(expected);
    }
}
