using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class NaturalStringComparerTests
{
    [Theory]
    [InlineData("file2", "file10")]
    [InlineData("file9", "file10")]
    [InlineData("v1.2.9", "v1.2.10")]
    [InlineData("a1", "a01")]
    [InlineData("a1b", "a01c")]
    [InlineData("a01b", "a1c")]
    [InlineData("a", "a0")]
    [InlineData("a0", "a00")]
    [InlineData("abc", "abd")]
    [InlineData("ab", "abc")]
    [InlineData("", "a")]
    [InlineData("1", "a")]
    [InlineData("999999999999999999999", "1000000000000000000000")]
    [InlineData("x123456789012345678901234567890", "x123456789012345678901234567891")]
    public void Compare_WhenFirstSortsBeforeSecond_ShouldBeNegativeAndSymmetric(string first, string second)
    {
        // Act
        int forward = NaturalStringComparer.Ordinal.Compare(first, second);
        int backward = NaturalStringComparer.Ordinal.Compare(second, first);

        // Assert
        forward.Should().BeNegative();
        backward.Should().BePositive();
    }

    [Theory]
    [InlineData("file10", "file10")]
    [InlineData("", "")]
    [InlineData("v1.2.10", "v1.2.10")]
    public void Compare_WhenStringsAreEqual_ShouldReturnZero(string first, string second)
    {
        // Act
        int result = NaturalStringComparer.Ordinal.Compare(first, second);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public void Compare_WhenOrdinal_ShouldPutUpperCaseFirst()
    {
        // Act
        int result = NaturalStringComparer.Ordinal.Compare("B2", "a10");

        // Assert
        result.Should().BeNegative();
    }

    [Fact]
    public void Compare_WhenIgnoringCase_ShouldTreatCasesAlike()
    {
        // Act
        int ordered = NaturalStringComparer.OrdinalIgnoreCase.Compare("a10", "B2");
        int equal = NaturalStringComparer.OrdinalIgnoreCase.Compare("FILE10", "file10");

        // Assert
        ordered.Should().BeNegative();
        equal.Should().Be(0);
    }

    [Fact]
    public void Compare_WhenOneIsNull_ShouldSortNullFirst()
    {
        // Act
        int nullFirst = NaturalStringComparer.Ordinal.Compare(null, "a");
        int nullSecond = NaturalStringComparer.Ordinal.Compare("a", null);
        int bothNull = NaturalStringComparer.Ordinal.Compare(null, null);

        // Assert
        nullFirst.Should().BeNegative();
        nullSecond.Should().BePositive();
        bothNull.Should().Be(0);
    }

    [Fact]
    public void Compare_WhenUsedToSort_ShouldOrderLikeAPerson()
    {
        // Arrange
        string[] names = { "img12.png", "img10.png", "img2.png", "img1.png", "img02.png", "img1a.png" };

        // Act
        string[] sorted = names.OrderBy(name => name, NaturalStringComparer.Ordinal).ToArray();

        // Assert
        sorted.Should().Equal("img1.png", "img1a.png", "img2.png", "img02.png", "img10.png", "img12.png");
    }

    [Fact]
    public void Compare_WhenLeadingZerosDiffer_ShouldBeTransitive()
    {
        // Arrange
        string[] values = { "a01b", "a1c", "a001b", "a1b" };

        // Act
        List<string> sorted = values.OrderBy(value => value, NaturalStringComparer.Ordinal).ToList();

        // Assert
        sorted.Should().Equal("a1b", "a01b", "a001b", "a1c");
        NaturalStringComparer.Ordinal.Compare("a1b", "a01b").Should().BeNegative();
        NaturalStringComparer.Ordinal.Compare("a01b", "a001b").Should().BeNegative();
        NaturalStringComparer.Ordinal.Compare("a001b", "a1c").Should().BeNegative();
        NaturalStringComparer.Ordinal.Compare("a1b", "a1c").Should().BeNegative();
    }

    [Theory]
    [InlineData("file10", "file10", true)]
    [InlineData("file10", "file010", false)]
    [InlineData("file10", "FILE10", false)]
    [InlineData("file2", "file10", false)]
    [InlineData(null, null, true)]
    [InlineData(null, "a", false)]
    public void Equals_WhenCompared_ShouldAgreeWithCompare(string? first, string? second, bool expected)
    {
        // Act
        bool result = NaturalStringComparer.Ordinal.Equals(first, second);

        // Assert
        result.Should().Be(expected);
        (NaturalStringComparer.Ordinal.Compare(first, second) == 0).Should().Be(expected);
    }

    [Fact]
    public void Equals_WhenIgnoringCase_ShouldMatchDifferentCases()
    {
        // Act
        bool result = NaturalStringComparer.OrdinalIgnoreCase.Equals("File10", "FILE10");

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("file10", "file10")]
    [InlineData("file10", "file010")]
    [InlineData("a0", "a000")]
    [InlineData("", "")]
    public void GetHashCode_WhenNormalizedFormsAreEqual_ShouldReturnTheSameHash(string first, string second)
    {
        // Act
        int firstHash = NaturalStringComparer.Ordinal.GetHashCode(first);
        int secondHash = NaturalStringComparer.Ordinal.GetHashCode(second);

        // Assert
        firstHash.Should().Be(secondHash);
    }

    [Fact]
    public void GetHashCode_WhenIgnoringCase_ShouldMatchDifferentCases()
    {
        // Act
        int lower = NaturalStringComparer.OrdinalIgnoreCase.GetHashCode("file10");
        int upper = NaturalStringComparer.OrdinalIgnoreCase.GetHashCode("FILE10");

        // Assert
        lower.Should().Be(upper);
    }

    [Fact]
    public void GetHashCode_WhenStringIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => NaturalStringComparer.Ordinal.GetHashCode(null);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("obj");
    }

    [Fact]
    public void GetHashCode_WhenUsedInAHashSet_ShouldDeduplicateIgnoringCase()
    {
        // Arrange
        HashSet<string> names = new HashSet<string>(NaturalStringComparer.OrdinalIgnoreCase);

        // Act
        bool first = names.Add("Chapter10");
        bool duplicate = names.Add("chapter10");
        bool different = names.Add("chapter010");

        // Assert
        first.Should().BeTrue();
        duplicate.Should().BeFalse();
        different.Should().BeTrue();
    }

    [Fact]
    public void Natural_WhenUsedViaStringComparer_ShouldSortNaturallyAndCaseSensitively()
    {
        // Arrange
        string[] names = { "b10", "b2", "B3" };

        // Act
        string[] sorted = names.OrderBy(name => name, StringComparer.Natural).ToArray();

        // Assert
        sorted.Should().Equal("B3", "b2", "b10");
        StringComparer.Natural.Should().BeSameAs(NaturalStringComparer.Ordinal);
    }

    [Fact]
    public void NaturalIgnoreCase_WhenUsedViaStringComparer_ShouldSortNaturallyIgnoringCase()
    {
        // Arrange
        string[] names = { "b10", "b2", "B3" };

        // Act
        string[] sorted = names.OrderBy(name => name, StringComparer.NaturalIgnoreCase).ToArray();

        // Assert
        sorted.Should().Equal("b2", "B3", "b10");
        StringComparer.NaturalIgnoreCase.Should().BeSameAs(NaturalStringComparer.OrdinalIgnoreCase);
    }
}
