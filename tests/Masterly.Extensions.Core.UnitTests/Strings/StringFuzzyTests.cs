using System;
using System.ComponentModel;
using Shouldly;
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
        result.ShouldBe(expected);
    }

    [Fact]
    public void ToClosestEnum_WhenInputMatchesExactly_ShouldReturnThatMember()
    {
        // Act
        Status? result = "Active".ToClosestEnum<Status>();

        // Assert
        result.ShouldBe(Status.Active);
    }

    [Fact]
    public void ToClosestEnum_WhenCaseAndSurroundingSpacesDiffer_ShouldStillMatch()
    {
        // Act
        Status? result = "  ARCHIVED ".ToClosestEnum<Status>();

        // Assert
        result.ShouldBe(Status.Archived);
    }

    [Fact]
    public void ToClosestEnum_WhenInputResemblesADescription_ShouldReturnTheDescribedMember()
    {
        // Act
        Status? result = "waiting for payment".ToClosestEnum<Status>();

        // Assert
        result.ShouldBe(Status.Pending);
    }

    [Fact]
    public void ToClosestEnum_WhenNothingIsCloseEnough_ShouldReturnNull()
    {
        // Act
        Status? result = "xyzqw".ToClosestEnum<Status>();

        // Assert
        result.ShouldBeNull();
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
        result.ShouldBeNull();
    }

    [Fact]
    public void ToClosestEnum_WhenMinSimilarityIsStrict_ShouldRejectALooseMatch()
    {
        // Act
        Status? loose = "actv".ToClosestEnum<Status>(0.5);
        Status? strict = "actv".ToClosestEnum<Status>(0.9);

        // Assert
        loose.ShouldBe(Status.Active);
        strict.ShouldBeNull();
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void ToClosestEnum_WhenMinSimilarityIsOutOfRange_ShouldThrowArgumentOutOfRangeException(double minSimilarity)
    {
        // Act
        Action act = () => "active".ToClosestEnum<Status>(minSimilarity);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("minSimilarity");
    }

    [Fact]
    public void ToClosestEnum_WhenScoresTie_ShouldReturnTheMemberDeclaredFirst()
    {
        // Act ("Sonday" is one edit away from both Sunday and Monday)
        DayOfWeek? result = "Sonday".ToClosestEnum<DayOfWeek>();

        // Assert
        result.ShouldBe(DayOfWeek.Sunday);
    }
}
