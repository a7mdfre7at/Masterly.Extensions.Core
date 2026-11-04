using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class TopologicalSortTests
{
    private const int DeepChainLength = 100_000;

    [Fact]
    public void TopologicalSort_WhenGraphIsAcyclic_ShouldPlaceDependenciesFirstKeepingInputOrderForTies()
    {
        // Arrange
        Dictionary<string, string[]> dependencies = new Dictionary<string, string[]>
        {
            ["app"] = new[] { "lib", "log" },
            ["lib"] = new[] { "core" },
            ["log"] = new[] { "core" },
            ["core"] = Array.Empty<string>(),
        };
        string[] source = { "app", "lib", "log", "core" };

        // Act
        IReadOnlyList<string> result = source.TopologicalSort(item => dependencies[item]);

        // Assert
        result.Should().Equal("core", "lib", "log", "app");
    }

    [Fact]
    public void TopologicalSort_WhenItemsHaveNoDependencies_ShouldKeepInputOrder()
    {
        // Act
        IReadOnlyList<int> result = new[] { 3, 1, 2 }.TopologicalSort(_ => null);

        // Assert
        result.Should().Equal(3, 1, 2);
    }

    [Fact]
    public void TopologicalSort_WhenDependenciesAreNotInSource_ShouldIncludeThem()
    {
        // Arrange
        Dictionary<string, string[]> dependencies = new Dictionary<string, string[]>
        {
            ["app"] = new[] { "lib" },
            ["lib"] = new[] { "core" },
        };

        // Act
        IReadOnlyList<string> result = new[] { "app" }.TopologicalSort(item => dependencies.GetValueOrDefault(item));

        // Assert
        result.Should().Equal("core", "lib", "app");
    }

    [Fact]
    public void TopologicalSort_WhenDependenciesFormCycle_ShouldThrowCyclicDependencyExceptionListingCycle()
    {
        // Arrange
        Dictionary<string, string[]> dependencies = new Dictionary<string, string[]>
        {
            ["A"] = new[] { "B" },
            ["B"] = new[] { "C" },
            ["C"] = new[] { "A" },
        };

        // Act
        Action act = () => new[] { "A" }.TopologicalSort(item => dependencies[item]);

        // Assert
        act.Should().Throw<CyclicDependencyException>()
            .Which.Cycle.Should().Equal("A", "B", "C", "A");
    }

    [Fact]
    public void TopologicalSort_WhenCycleDoesNotIncludeRoot_ShouldListOnlyCycleMembers()
    {
        // Arrange
        Dictionary<string, string[]> dependencies = new Dictionary<string, string[]>
        {
            ["root"] = new[] { "X" },
            ["X"] = new[] { "Y" },
            ["Y"] = new[] { "X" },
        };

        // Act
        Action act = () => new[] { "root" }.TopologicalSort(item => dependencies[item]);

        // Assert
        act.Should().Throw<CyclicDependencyException>()
            .Which.Cycle.Should().Equal("X", "Y", "X");
    }

    [Fact]
    public void TopologicalSort_WhenItemDependsOnItself_ShouldThrowCyclicDependencyException()
    {
        // Act
        Action act = () => new[] { "A" }.TopologicalSort(item => new[] { item });

        // Assert
        act.Should().Throw<CyclicDependencyException>()
            .Which.Cycle.Should().Equal("A", "A");
    }

    [Fact]
    public void TopologicalSort_WhenChainIsVeryDeep_ShouldNotOverflowTheStack()
    {
        // Act
        IReadOnlyList<int> result = new[] { 0 }.TopologicalSort(
            item => item < DeepChainLength - 1 ? new[] { item + 1 } : null);

        // Assert
        result.Should().HaveCount(DeepChainLength);
        result[0].Should().Be(DeepChainLength - 1);
        result[DeepChainLength - 1].Should().Be(0);
    }

    [Fact]
    public void TopologicalSort_WhenComparerGiven_ShouldTreatEqualItemsAsOne()
    {
        // Arrange
        Dictionary<string, string[]> dependencies = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["A"] = new[] { "b" },
            ["B"] = Array.Empty<string>(),
        };

        // Act
        IReadOnlyList<string> result = new[] { "B", "A" }.TopologicalSort(
            item => dependencies[item],
            StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Should().Equal("B", "A");
    }

    [Fact]
    public void TopologicalSort_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<string> source = null!;

        // Act
        Action act = () => source.TopologicalSort(_ => null);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void TopologicalSort_WhenDependenciesSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { "A" }.TopologicalSort(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("dependenciesSelector");
    }

    [Fact]
    public void CyclicDependencyException_WhenCreated_ShouldDescribeCycleInMessage()
    {
        // Act
        CyclicDependencyException result = new CyclicDependencyException(new object[] { "A", "B", "A" });

        // Assert
        result.Message.Should().Be("Cyclic dependency detected: A -> B -> A");
        result.Cycle.Should().Equal("A", "B", "A");
        result.Should().BeAssignableTo<InvalidOperationException>();
    }

    [Fact]
    public void CyclicDependencyException_WhenCycleIsNull_ShouldExposeEmptyCycle()
    {
        // Act
        CyclicDependencyException result = new CyclicDependencyException(null!);

        // Assert
        result.Cycle.Should().BeEmpty();
    }
}
