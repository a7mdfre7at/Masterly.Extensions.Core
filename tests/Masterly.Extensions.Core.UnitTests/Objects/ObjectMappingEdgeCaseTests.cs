using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

public sealed class ObjectMappingEdgeCaseTests
{
    [Fact]
    public void MapTo_WhenTheSameDictionaryIsReferencedTwice_ShouldCopyItOnceAndShareTheCopy()
    {
        // Arrange
        Dictionary<string, int> scores = new Dictionary<string, int> { ["ann"] = 3 };
        ScoreBoard source = new ScoreBoard { Current = scores, Previous = scores };

        // Act
        ScoreBoard copy = source.MapTo<ScoreBoard>();

        // Assert
        copy.Current.Should().NotBeSameAs(scores).And.BeEquivalentTo(scores);
        copy.Previous.Should().BeSameAs(copy.Current);
    }

    [Fact]
    public void MapTo_WhenADictionaryTypeCannotBeCreatedEmpty_ShouldKeepTheReference()
    {
        // Arrange: ReadOnlyDictionary has no parameterless constructor and no Comparer property.
        ReadOnlyDictionary<string, int> limits = new ReadOnlyDictionary<string, int>(
            new Dictionary<string, int> { ["max"] = 10 });
        LimitsHolder source = new LimitsHolder { Limits = limits };

        // Act
        LimitsHolder copy = source.MapTo<LimitsHolder>();

        // Assert
        copy.Limits.Should().BeSameAs(limits);
    }

    [Fact]
    public void MapTo_WhenAComplexValueHasATypeConverterToTheSimpleTarget_ShouldConvertIt()
    {
        // Arrange
        Reading source = new Reading { Temperature = new Celsius(21.5) };

        // Act
        ReadingDto dto = source.MapTo<ReadingDto>();

        // Assert
        dto.Temperature.Should().Be(21.5);
    }

    [Fact]
    public void MapTo_WhenASourcePropertyHasAPrivateGetter_ShouldNotReadIt()
    {
        // Arrange
        Credentials source = new Credentials { User = "ann", Secret = "s3cret" };

        // Act
        CredentialsDto dto = source.MapTo<CredentialsDto>();

        // Assert
        dto.User.Should().Be("ann");
        dto.Secret.Should().BeNull();
    }

    [Fact]
    public void MapTo_WhenPropertyIsAMultiDimensionalArray_ShouldKeepTheReference()
    {
        // Arrange
        int[,] cells = { { 1, 2 }, { 3, 4 } };
        Grid source = new Grid { Cells = cells };

        // Act
        Grid copy = source.MapTo<Grid>();

        // Assert
        copy.Cells.Should().BeSameAs(cells);
    }

    [Fact]
    public void MapTo_WhenPropertyIsANonGenericCollectionInterface_ShouldKeepTheReference()
    {
        // Arrange
        ArrayList items = new ArrayList { 1, "two" };
        LooseBag source = new LooseBag { Items = items };

        // Act
        LooseBag copy = source.MapTo<LooseBag>();

        // Assert
        copy.Items.Should().BeSameAs(items);
    }

    [Fact]
    public void UpdateFrom_WhenTargetAlreadyHoldsTheSourcesNestedObject_ShouldLeaveItInPlace()
    {
        // Arrange
        Home shared = new Home { City = "Amman" };
        Resident target = new Resident { Name = "old", Home = shared };
        Resident source = new Resident { Name = "new", Home = shared };

        // Act
        target.UpdateFrom(source);

        // Assert
        target.Name.Should().Be("new");
        target.Home.Should().BeSameAs(shared);
        shared.City.Should().Be("Amman");
    }

    public sealed class ScoreBoard
    {
        public Dictionary<string, int>? Current { get; set; }

        public Dictionary<string, int>? Previous { get; set; }
    }

    public sealed class LimitsHolder
    {
        public ReadOnlyDictionary<string, int>? Limits { get; set; }
    }

    public sealed class Reading
    {
        public Celsius Temperature { get; set; }
    }

    public sealed class ReadingDto
    {
        public double Temperature { get; set; }
    }

    public sealed class Credentials
    {
        public string? User { get; set; }

        public string? Secret { private get; set; }
    }

    public sealed class CredentialsDto
    {
        public string? User { get; set; }

        public string? Secret { get; set; }
    }

    public sealed class Grid
    {
        public int[,]? Cells { get; set; }
    }

    public sealed class LooseBag
    {
        public IList? Items { get; set; }
    }

    public sealed class Home
    {
        public string? City { get; set; }
    }

    public sealed class Resident
    {
        public string? Name { get; set; }

        public Home? Home { get; set; }
    }
}
