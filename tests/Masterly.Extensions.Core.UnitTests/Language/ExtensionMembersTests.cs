using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Language;

/// <summary>
/// Exercises the C# 14 extension members through the syntax they were written for:
/// properties, static members and operators on BCL types.
/// </summary>
public sealed class ExtensionMembersTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("a", false)]
    public void IsBlank_WhenReadAsProperty_ShouldMatchIsNullOrWhiteSpace(string? text, bool expected)
    {
        // Act
        bool result = text.IsBlank;

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void StringTimesInt_WhenUsedAsOperator_ShouldRepeatTheText()
    {
        // Act
        string result = "ab" * 3;

        // Assert
        result.Should().Be("ababab");
    }

    [Fact]
    public void StringTimesInt_WhenCountIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => _ = "ab" * -1;

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("count");
    }

    [Fact]
    public void GuidIsEmpty_WhenReadAsProperty_ShouldBeTrueOnlyForEmptyGuid()
    {
        // Arrange
        Guid empty = Guid.Empty;
        Guid value = Guid.NewGuid();

        // Assert
        empty.IsEmpty.Should().BeTrue();
        value.IsEmpty.Should().BeFalse();
    }

    [Fact]
    public void GuidNewShortId_WhenCalledAsStaticMember_ShouldRoundTripThroughFromShortId()
    {
        // Act
        string id = Guid.NewShortId();

        // Assert
        id.Should().HaveLength(22);
        id.FromShortId().ToShortId().Should().Be(id);
    }

    [Fact]
    public void TimeSpanFromWeeks_WhenCalledAsStaticMember_ShouldReturnSevenDaysPerWeek()
    {
        // Act
        TimeSpan result = TimeSpan.FromWeeks(2);

        // Assert
        result.Should().Be(TimeSpan.FromDays(14));
    }

    [Fact]
    public void DateTimeFromUnixTimeSeconds_WhenCalledAsStaticMember_ShouldMatchDateTimeOffset()
    {
        // Arrange
        const long seconds = 1715774400;

        // Act
        DateTime result = DateTime.FromUnixTimeSeconds(seconds);

        // Assert
        result.Should().Be(DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime);
        result.Kind.Should().Be(DateTimeKind.Utc);
        DateTime.FromUnixTimeMilliseconds(seconds * 1000).Should().Be(result);
    }

    [Fact]
    public void DictionaryPlusDictionary_WhenUsedAsOperator_ShouldMergeWithRightSideWinning()
    {
        // Arrange
        Dictionary<string, int> defaults = new Dictionary<string, int> { ["timeout"] = 30, ["retries"] = 3 };
        Dictionary<string, int> overrides = new Dictionary<string, int> { ["timeout"] = 5, ["verbose"] = 1 };

        // Act
        Dictionary<string, int> merged = defaults + overrides;

        // Assert
        merged.Should().Equal(new Dictionary<string, int> { ["timeout"] = 5, ["retries"] = 3, ["verbose"] = 1 });
        defaults.Should().HaveCount(2, "the operands are not modified");
    }
}
