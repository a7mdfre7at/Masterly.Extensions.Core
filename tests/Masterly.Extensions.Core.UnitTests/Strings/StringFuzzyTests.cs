using System;
using System.ComponentModel;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringFuzzyTests
{
    public enum Status
    {
        [Description("Waiting for payment")]
        Pending,

        Active,

        Suspended,

        Archived,
    }

    [Theory]
    [InlineData("pendng", Status.Pending)]
    [InlineData("Actve", Status.Active)]
    [InlineData("suspnded", Status.Suspended)]
    [InlineData("archive", Status.Archived)]
    public void ToClosestEnum_WhenInputHasATypo_ShouldReturnTheClosestMember(string text, Status expected)
    {
        // Act
        Status? result = text.ToClosestEnum<Status>();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToClosestEnum_WhenInputMatchesExactly_ShouldReturnThatMember()
    {
        // Act
        Status? result = "Active".ToClosestEnum<Status>();

        // Assert
        result.Should().Be(Status.Active);
    }

    [Fact]
    public void ToClosestEnum_WhenCaseAndSurroundingSpacesDiffer_ShouldStillMatch()
    {
        // Act
        Status? result = "  ARCHIVED ".ToClosestEnum<Status>();

        // Assert
        result.Should().Be(Status.Archived);
    }

    [Fact]
    public void ToClosestEnum_WhenInputResemblesADescription_ShouldReturnTheDescribedMember()
    {
        // Act
        Status? result = "waiting for payment".ToClosestEnum<Status>();

        // Assert
        result.Should().Be(Status.Pending);
    }

    [Fact]
    public void ToClosestEnum_WhenNothingIsCloseEnough_ShouldReturnNull()
    {
        // Act
        Status? result = "xyzqw".ToClosestEnum<Status>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToClosestEnum_WhenInputIsNullOrBlank_ShouldReturnNull(string? text)
    {
        // Act
        Status? result = text.ToClosestEnum<Status>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ToClosestEnum_WhenMinSimilarityIsStrict_ShouldRejectALooseMatch()
    {
        // Act
        Status? loose = "actv".ToClosestEnum<Status>(0.5);
        Status? strict = "actv".ToClosestEnum<Status>(0.9);

        // Assert
        loose.Should().Be(Status.Active);
        strict.Should().BeNull();
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void ToClosestEnum_WhenMinSimilarityIsOutOfRange_ShouldThrowArgumentOutOfRangeException(double minSimilarity)
    {
        // Act
        Action act = () => "active".ToClosestEnum<Status>(minSimilarity);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("minSimilarity");
    }

    [Fact]
    public void ToClosestEnum_WhenScoresTie_ShouldReturnTheMemberDeclaredFirst()
    {
        // Act ("Sonday" is one edit away from both Sunday and Monday)
        DayOfWeek? result = "Sonday".ToClosestEnum<DayOfWeek>();

        // Assert
        result.Should().Be(DayOfWeek.Sunday);
    }
}
