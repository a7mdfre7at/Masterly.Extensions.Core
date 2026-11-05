using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

internal sealed class TreeItem
{
    public TreeItem(string name, params TreeItem[] children)
    {
        Name = name;
        Children = children.Length == 0 ? null : children.ToList();
    }

    public string Name { get; }

    public List<TreeItem>? Children { get; }
}

public sealed class RecursiveSelectTests
{
    // Root1 -> (A -> A1), B; Root2.
    private static readonly TreeItem[] Forest =
    {
        new TreeItem("Root1", new TreeItem("A", new TreeItem("A1")), new TreeItem("B")),
        new TreeItem("Root2"),
    };

    [Fact]
    public void RecursiveSelect_WhenOnlyChildSelectorGiven_ShouldFlattenDepthFirst()
    {
        // Act
        IEnumerable<TreeItem> result = Forest.RecursiveSelect(item => item.Children);

        // Assert
        result.Select(item => item.Name).ShouldBe(new[] { "Root1", "A", "A1", "B", "Root2" });
    }

    [Fact]
    public void RecursiveSelect_WhenSelectorGiven_ShouldProjectEveryItem()
    {
        // Act
        IEnumerable<string> result = Forest.RecursiveSelect(item => item.Children, item => item.Name.ToLowerInvariant());

        // Assert
        result.ShouldBe(new[] { "root1", "a", "a1", "b", "root2" });
    }

    [Fact]
    public void RecursiveSelect_WhenSelectorTakesIndex_ShouldPassIndexAmongSiblings()
    {
        // Act
        IEnumerable<string> result = Forest.RecursiveSelect(
            item => item.Children,
            (item, index) => $"{item.Name}:{index}");

        // Assert
        result.ShouldBe(new[] { "Root1:0", "A:0", "A1:0", "B:1", "Root2:1" });
    }

    [Fact]
    public void RecursiveSelect_WhenSelectorTakesIndexAndDepth_ShouldPassDepthStartingAtZero()
    {
        // Act
        IEnumerable<string> result = Forest.RecursiveSelect(
            item => item.Children,
            (item, index, depth) => $"{item.Name}:{index}:{depth}");

        // Assert
        result.ShouldBe(new[] { "Root1:0:0", "A:0:1", "A1:0:2", "B:1:1", "Root2:1:0" });
    }

    [Fact]
    public void RecursiveSelect_WhenSourceIsEmpty_ShouldReturnEmpty()
    {
        // Act
        IEnumerable<TreeItem> result = Array.Empty<TreeItem>().RecursiveSelect(item => item.Children);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void RecursiveSelect_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<TreeItem> source = null!;

        // Act
        Action act = () => source.RecursiveSelect(item => item.Children);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void RecursiveSelect_WhenChildSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Forest.RecursiveSelect(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("childSelector");
    }

    [Fact]
    public void RecursiveSelect_WhenItemSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Forest.RecursiveSelect(item => item.Children, (Func<TreeItem, string>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("selector");
    }

    [Fact]
    public void RecursiveSelect_WhenIndexSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Forest.RecursiveSelect(item => item.Children, (Func<TreeItem, int, string>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("selector");
    }

    [Fact]
    public void RecursiveSelect_WhenDepthSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Forest.RecursiveSelect(item => item.Children, (Func<TreeItem, int, int, string>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("selector");
    }
}
