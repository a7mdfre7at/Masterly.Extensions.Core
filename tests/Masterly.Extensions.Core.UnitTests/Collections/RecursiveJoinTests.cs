using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

internal sealed record Category(int Id, int? ParentId, string Name);

internal sealed record CodedCategory(string Code, string? ParentCode, string Name);

internal sealed record TreeNode(string Name, int Index, int Depth, IReadOnlyList<TreeNode> Children);

public sealed class RecursiveJoinTests
{
    // Root(1) -> A(2) -> Grandchild(4); Root(1) -> B(3); SecondRoot(5).
    private static readonly Category[] Categories =
    {
        new Category(1, null, "Root"),
        new Category(2, 1, "A"),
        new Category(3, 1, "B"),
        new Category(4, 2, "Grandchild"),
        new Category(5, null, "SecondRoot"),
    };

    [Fact]
    public void RecursiveJoin_WhenRootParentKeyIsNullableNull_ShouldBuildTreeInsteadOfThrowing()
    {
        // Act
        List<TreeNode> roots = Categories.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Category item, IEnumerable<TreeNode> children) => new TreeNode(item.Name, 0, 0, children.ToList()))
            .ToList();

        // Assert
        roots.Select(node => node.Name).ShouldBe(new[] { "Root", "SecondRoot" });
        roots[0].Children.Select(node => node.Name).ShouldBe(new[] { "A", "B" });
        roots[0].Children[0].Children.Select(node => node.Name).ShouldBe(new[] { "Grandchild" });
        roots[1].Children.ShouldBeEmpty();
    }

    [Fact]
    public void RecursiveJoin_WhenSelectorTakesIndex_ShouldPassIndexAmongSiblingsNotDepth()
    {
        // Act
        List<TreeNode> roots = Categories.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Category item, int index, IEnumerable<TreeNode> children) =>
                new TreeNode(item.Name, index, 0, children.ToList()))
            .ToList();

        // Assert
        roots.Select(node => node.Index).ShouldBe(new[] { 0, 1 });
        roots[0].Children.Select(node => node.Index).ShouldBe(new[] { 0, 1 });
        roots[0].Children[0].Children.Select(node => node.Index).ShouldBe(new[] { 0 });
    }

    [Fact]
    public void RecursiveJoin_WhenSelectorTakesIndexAndDepth_ShouldPassZeroDepthForRootsAndIncrementForChildren()
    {
        // Act
        List<TreeNode> roots = Categories.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Category item, int index, int depth, IEnumerable<TreeNode> children) =>
                new TreeNode(item.Name, index, depth, children.ToList()))
            .ToList();

        // Assert
        roots.Select(node => node.Depth).ShouldBe(new[] { 0, 0 });
        roots[0].Children.Select(node => node.Depth).ShouldBe(new[] { 1, 1 });
        roots[0].Children.Select(node => node.Index).ShouldBe(new[] { 0, 1 });
        roots[0].Children[0].Children.Single().Depth.ShouldBe(2);
    }

    [Fact]
    public void RecursiveJoin_WhenParentKeyMatchesNoItem_ShouldTreatItemAsRoot()
    {
        // Arrange
        Category[] items = { new Category(10, 99, "Orphan"), new Category(11, 10, "Child") };

        // Act
        List<TreeNode> roots = items.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Category item, IEnumerable<TreeNode> children) => new TreeNode(item.Name, 0, 0, children.ToList()))
            .ToList();

        // Assert
        roots.ShouldHaveSingleItem().Name.ShouldBe("Orphan");
        roots[0].Children.Single().Name.ShouldBe("Child");
    }

    [Fact]
    public void RecursiveJoin_WhenSourceIsEmpty_ShouldReturnNoRoots()
    {
        // Act
        IEnumerable<TreeNode> roots = Array.Empty<Category>().RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Category item, IEnumerable<TreeNode> children) => new TreeNode(item.Name, 0, 0, children.ToList()));

        // Assert
        roots.ShouldBeEmpty();
    }

    [Fact]
    public void RecursiveJoin_WhenComparerGivenWithChildrenSelector_ShouldUseItToMatchKeys()
    {
        // Arrange
        CodedCategory[] items = { new CodedCategory("ROOT", null, "Root"), new CodedCategory("x", "root", "Child") };

        // Act
        List<TreeNode> roots = items.RecursiveJoin(
            c => c.Code,
            c => c.ParentCode,
            (CodedCategory item, IEnumerable<TreeNode> children) => new TreeNode(item.Name, 0, 0, children.ToList()),
            StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Assert
        roots.ShouldHaveSingleItem().Children.Single().Name.ShouldBe("Child");
    }

    [Fact]
    public void RecursiveJoin_WhenComparerGivenWithIndexSelector_ShouldUseItToMatchKeys()
    {
        // Arrange
        CodedCategory[] items =
        {
            new CodedCategory("ROOT", null, "Root"),
            new CodedCategory("x", "root", "First"),
            new CodedCategory("y", "Root", "Second"),
        };

        // Act
        List<TreeNode> roots = items.RecursiveJoin(
            c => c.Code,
            c => c.ParentCode,
            (CodedCategory item, int index, IEnumerable<TreeNode> children) =>
                new TreeNode(item.Name, index, 0, children.ToList()),
            StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Assert
        roots.ShouldHaveSingleItem();
        roots[0].Children.Select(node => node.Index).ShouldBe(new[] { 0, 1 });
    }

    [Fact]
    public void RecursiveJoin_WhenComparerIsNull_ShouldUseDefaultComparer()
    {
        // Arrange
        CodedCategory[] items = { new CodedCategory("ROOT", null, "Root"), new CodedCategory("x", "root", "Child") };

        // Act
        List<TreeNode> roots = items.RecursiveJoin(
            c => c.Code,
            c => c.ParentCode,
            (CodedCategory item, int index, int depth, IEnumerable<TreeNode> children) =>
                new TreeNode(item.Name, index, depth, children.ToList()),
            null)
            .ToList();

        // Assert
        roots.Select(node => node.Name).ShouldBe(new[] { "Root", "Child" });
    }

    [Fact]
    public void RecursiveJoin_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Category> source = null!;

        // Act
        Action act = () => source.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Category item, IEnumerable<TreeNode> children) => new TreeNode(item.Name, 0, 0, children.ToList()));

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void RecursiveJoin_WhenParentKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Categories.RecursiveJoin(
            null!,
            c => c.ParentId,
            (Category item, IEnumerable<TreeNode> children) => new TreeNode(item.Name, 0, 0, children.ToList()));

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("parentKeySelector");
    }

    [Fact]
    public void RecursiveJoin_WhenChildKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Categories.RecursiveJoin(
            c => (int?)c.Id,
            null!,
            (Category item, IEnumerable<TreeNode> children) => new TreeNode(item.Name, 0, 0, children.ToList()));

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("childKeySelector");
    }

    [Fact]
    public void RecursiveJoin_WhenChildrenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Categories.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Func<Category, IEnumerable<TreeNode>, TreeNode>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("resultSelector");
    }

    [Fact]
    public void RecursiveJoin_WhenIndexSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Categories.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Func<Category, int, IEnumerable<TreeNode>, TreeNode>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("resultSelector");
    }

    [Fact]
    public void RecursiveJoin_WhenDepthSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Categories.RecursiveJoin(
            c => (int?)c.Id,
            c => c.ParentId,
            (Func<Category, int, int, IEnumerable<TreeNode>, TreeNode>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("resultSelector");
    }
}
