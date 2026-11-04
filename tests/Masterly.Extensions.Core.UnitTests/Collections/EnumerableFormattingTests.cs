using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableFormattingTests
{
    private const string InvariantCultureName = "";

    [Fact]
    public void ToTable_WhenItemsAreRecords_ShouldDrawABoxWithNumbersRightAligned()
    {
        // Arrange
        using CultureScope culture = new CultureScope(InvariantCultureName);
        Person[] people = { new Person("Ahmad", 30), new Person("Bo", 7) };

        // Act
        string table = people.ToTable();

        // Assert
        table.Should().Be(Lines(
            "┌───────┬─────┐",
            "│ Name  │ Age │",
            "├───────┼─────┤",
            "│ Ahmad │  30 │",
            "│ Bo    │   7 │",
            "└───────┴─────┘"));
    }

    [Fact]
    public void ToTable_WhenHeaderIsWiderThanValues_ShouldUseTheHeaderWidth()
    {
        // Arrange
        using CultureScope culture = new CultureScope(InvariantCultureName);
        Product[] products = { new Product("A", 1.5m) };

        // Act
        string table = products.ToTable();

        // Assert
        table.Should().Be(Lines(
            "┌───────┬───────┐",
            "│ Title │ Price │",
            "├───────┼───────┤",
            "│ A     │   1.5 │",
            "└───────┴───────┘"));
    }

    [Fact]
    public void ToTable_WhenListIsEmpty_ShouldDrawOnlyTheHeader()
    {
        // Act
        string table = new List<Person>().ToTable();

        // Assert
        table.Should().Be(Lines(
            "┌──────┬─────┐",
            "│ Name │ Age │",
            "├──────┼─────┤",
            "└──────┴─────┘"));
    }

    [Fact]
    public void ToTable_WhenItemsAreNumbers_ShouldUseASingleRightAlignedValueColumn()
    {
        // Arrange
        using CultureScope culture = new CultureScope(InvariantCultureName);

        // Act
        string table = new[] { 1, 22, 333 }.ToTable();

        // Assert
        table.Should().Be(Lines(
            "┌───────┐",
            "│ Value │",
            "├───────┤",
            "│     1 │",
            "│    22 │",
            "│   333 │",
            "└───────┘"));
    }

    [Fact]
    public void ToTable_WhenItemsAreStrings_ShouldUseASingleLeftAlignedValueColumn()
    {
        // Act
        string table = new[] { "a", "longer" }.ToTable();

        // Assert
        table.Should().Be(Lines(
            "┌────────┐",
            "│ Value  │",
            "├────────┤",
            "│ a      │",
            "│ longer │",
            "└────────┘"));
    }

    [Fact]
    public void ToTable_WhenAValueIsNull_ShouldWriteAnEmptyCell()
    {
        // Arrange
        using CultureScope culture = new CultureScope(InvariantCultureName);
        Person[] people = { new Person(null, 5) };

        // Act
        string table = people.ToTable();

        // Assert
        table.Should().Be(Lines(
            "┌──────┬─────┐",
            "│ Name │ Age │",
            "├──────┼─────┤",
            "│      │   5 │",
            "└──────┴─────┘"));
    }

    [Fact]
    public void ToTable_WhenACellContainsNewLines_ShouldReplaceThemWithSpaces()
    {
        // Arrange
        using CultureScope culture = new CultureScope(InvariantCultureName);
        Person[] people = { new Person("a\r\nb\nc\rd", 1) };

        // Act
        string table = people.ToTable();

        // Assert
        table.Should().Be(Lines(
            "┌─────────┬─────┐",
            "│ Name    │ Age │",
            "├─────────┼─────┤",
            "│ a b c d │   1 │",
            "└─────────┴─────┘"));
    }

    [Fact]
    public void ToTable_WhenCultureIsGerman_ShouldFormatNumbersWithTheCurrentCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string table = new[] { 1.5 }.ToTable();

        // Assert
        table.Should().Contain("│   1,5 │");
    }

    [Fact]
    public void ToTable_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Person> source = null!;

        // Act
        Action act = () => source.ToTable();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToMarkdownTable_WhenItemsAreRecords_ShouldRightAlignNumericColumns()
    {
        // Arrange
        using CultureScope culture = new CultureScope(InvariantCultureName);
        Person[] people = { new Person("Ahmad", 30), new Person("Bo", 7) };

        // Act
        string table = people.ToMarkdownTable();

        // Assert
        table.Should().Be(Lines(
            "| Name | Age |",
            "| --- | ---: |",
            "| Ahmad | 30 |",
            "| Bo | 7 |"));
    }

    [Fact]
    public void ToMarkdownTable_WhenACellContainsAPipe_ShouldEscapeIt()
    {
        // Arrange
        using CultureScope culture = new CultureScope(InvariantCultureName);
        Person[] people = { new Person("A|B", 1) };

        // Act
        string table = people.ToMarkdownTable();

        // Assert
        table.Should().Be(Lines(
            "| Name | Age |",
            "| --- | ---: |",
            "| A\\|B | 1 |"));
    }

    [Fact]
    public void ToMarkdownTable_WhenListIsEmpty_ShouldWriteOnlyTheHeader()
    {
        // Act
        string table = new List<Person>().ToMarkdownTable();

        // Assert
        table.Should().Be(Lines(
            "| Name | Age |",
            "| --- | ---: |"));
    }

    [Fact]
    public void ToMarkdownTable_WhenItemsAreStrings_ShouldUseALeftAlignedValueColumn()
    {
        // Act
        string table = new[] { "x", null }.ToMarkdownTable();

        // Assert
        table.Should().Be(Lines(
            "| Value |",
            "| --- |",
            "| x |",
            "|  |"));
    }

    [Fact]
    public void ToMarkdownTable_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Person> source = null!;

        // Act
        Action act = () => source.ToMarkdownTable();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToTreeString_WhenRootHasNestedChildren_ShouldDrawBranchLines()
    {
        // Arrange
        TreeNode root = Node(
            "src",
            Node("Strings", Node("Casing.cs"), Node("Text.cs")),
            Node("Tasks", Node("Retry.cs")));

        // Act
        string tree = root.ToTreeString(node => node.Children, node => node.Name);

        // Assert
        tree.Should().Be(Lines(
            "src",
            "├── Strings",
            "│   ├── Casing.cs",
            "│   └── Text.cs",
            "└── Tasks",
            "    └── Retry.cs"));
    }

    [Fact]
    public void ToTreeString_WhenRootHasNoChildren_ShouldWriteOnlyItsLabel()
    {
        // Act
        string tree = Node("alone").ToTreeString(node => node.Children, node => node.Name);

        // Assert
        tree.Should().Be("alone");
    }

    [Fact]
    public void ToTreeString_WhenChildrenSelectorReturnsNull_ShouldTreatTheNodeAsALeaf()
    {
        // Arrange
        TreeNode root = Node("root", Node("leaf"));

        // Act
        string tree = root.ToTreeString(
            node => node.Children.Count == 0 ? null : node.Children,
            node => node.Name);

        // Assert
        tree.Should().Be(Lines("root", "└── leaf"));
    }

    [Fact]
    public void ToTreeString_WhenALabelIsNull_ShouldWriteAnEmptyLabel()
    {
        // Arrange
        TreeNode root = Node("root", Node("unnamed"), Node("b"));

        // Act
        string tree = root.ToTreeString(
            node => node.Children,
            node => node.Name == "unnamed" ? null : node.Name);

        // Assert
        tree.Should().Be(Lines("root", "├── ", "└── b"));
    }

    [Fact]
    public void ToTreeString_WhenGivenAForest_ShouldRenderEachTreeInOrder()
    {
        // Arrange
        TreeNode[] roots = { Node("first", Node("a"), Node("b")), Node("second", Node("c", Node("d"))) };

        // Act
        string tree = roots.ToTreeString(node => node.Children, node => node.Name);

        // Assert
        tree.Should().Be(Lines(
            "first",
            "├── a",
            "└── b",
            "second",
            "└── c",
            "    └── d"));
    }

    [Fact]
    public void ToTreeString_WhenForestIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string tree = Array.Empty<TreeNode>().ToTreeString(node => node.Children, node => node.Name);

        // Assert
        tree.Should().BeEmpty();
    }

    [Fact]
    public void ToTreeString_WhenTreeIs500LevelsDeep_ShouldRenderEveryLevelWithoutOverflowing()
    {
        // Arrange
        TreeNode root = Chain(500);

        // Act
        string tree = root.ToTreeString(node => node.Children, node => node.Name);

        // Assert
        string[] lines = tree.Split(Environment.NewLine);
        lines.Should().HaveCount(500);
        lines[0].Should().Be("0");
        lines[1].Should().Be("└── 1");
        lines[^1].Should().Be($"{new string(' ', 4 * 498)}└── 499");
    }

    [Fact]
    public void ToTreeString_WhenANodeIsItsOwnChild_ShouldThrowInvalidOperationException()
    {
        // Arrange
        TreeNode loop = Node("loop");
        loop.Children.Add(loop);

        // Act
        Action act = () => loop.ToTreeString(node => node.Children, node => node.Name);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ToTreeString_WhenChildrenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Node("root").ToTreeString(null!, node => node.Name);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("childrenSelector");
    }

    [Fact]
    public void ToTreeString_WhenLabelSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Node("root").ToTreeString(node => node.Children, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("labelSelector");
    }

    [Fact]
    public void ToTreeString_WhenRootsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<TreeNode> roots = null!;

        // Act
        Action act = () => roots.ToTreeString(node => node.Children, node => node.Name);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("roots");
    }

    [Fact]
    public void GroupAdjacent_WhenAKeyComesBackLater_ShouldStartANewGroup()
    {
        // Arrange
        string[] items = { "A1", "A2", "B1", "A3" };

        // Act
        List<(char Key, IReadOnlyList<string> Items)> groups = items.GroupAdjacent(item => item[0]).ToList();

        // Assert
        groups.Select(group => group.Key).Should().Equal('A', 'B', 'A');
        groups[0].Items.Should().Equal("A1", "A2");
        groups[1].Items.Should().Equal("B1");
        groups[2].Items.Should().Equal("A3");
    }

    [Fact]
    public void GroupAdjacent_WhenAllKeysAreEqual_ShouldReturnOneGroup()
    {
        // Act
        List<(int Key, IReadOnlyList<int> Items)> groups = new[] { 2, 4, 6 }.GroupAdjacent(item => item % 2).ToList();

        // Assert
        groups.Should().ContainSingle();
        groups[0].Key.Should().Be(0);
        groups[0].Items.Should().Equal(2, 4, 6);
    }

    [Fact]
    public void GroupAdjacent_WhenKeyIsNull_ShouldGroupNullKeysTogether()
    {
        // Arrange
        string?[] items = { null, null, "x" };

        // Act
        List<(string? Key, IReadOnlyList<string?> Items)> groups = items.GroupAdjacent(item => item).ToList();

        // Assert
        groups.Select(group => group.Items.Count).Should().Equal(2, 1);
    }

    [Fact]
    public void GroupAdjacent_WhenSourceIsEmpty_ShouldReturnNoGroups()
    {
        // Act
        IEnumerable<(int Key, IReadOnlyList<int> Items)> groups = Array.Empty<int>().GroupAdjacent(item => item);

        // Assert
        groups.Should().BeEmpty();
    }

    [Fact]
    public void GroupAdjacent_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.GroupAdjacent(item => item);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GroupAdjacent_WhenKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.GroupAdjacent<int, int>(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("keySelector");
    }

    [Fact]
    public void ClosestMatch_WhenInputHasATypo_ShouldReturnTheClosestCandidate()
    {
        // Arrange
        string[] commands = { "start", "stop", "status" };

        // Act
        string? result = commands.ClosestMatch("statsu");

        // Assert
        result.Should().Be("status");
    }

    [Fact]
    public void ClosestMatch_WhenCaseDiffers_ShouldIgnoreCase()
    {
        // Act
        string? result = new[] { "Deploy", "STATUS" }.ClosestMatch("status");

        // Assert
        result.Should().Be("STATUS");
    }

    [Fact]
    public void ClosestMatch_WhenNothingIsCloseEnough_ShouldReturnNull()
    {
        // Act
        string? result = new[] { "build", "test" }.ClosestMatch("xyzzy");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ClosestMatch_WhenSimilarityEqualsTheDefaultThreshold_ShouldReturnTheCandidate()
    {
        // Act
        string? result = new[] { "abcd" }.ClosestMatch("abxy");

        // Assert
        result.Should().Be("abcd");
    }

    [Fact]
    public void ClosestMatch_WhenCandidatesTie_ShouldReturnTheEarliest()
    {
        // Act
        string? result = new[] { "abcx", "abcy" }.ClosestMatch("abcz");

        // Assert
        result.Should().Be("abcx");
    }

    [Fact]
    public void ClosestMatch_WhenCandidatesContainNull_ShouldSkipIt()
    {
        // Arrange
        string[] candidates = { null!, "status" };

        // Act
        string? result = candidates.ClosestMatch("status");

        // Assert
        result.Should().Be("status");
    }

    [Fact]
    public void ClosestMatch_WhenCandidatesAreEmpty_ShouldReturnNull()
    {
        // Act
        string? result = Array.Empty<string>().ClosestMatch("status");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ClosestMatchWithThreshold_WhenThresholdIsHigh_ShouldRejectAMatchTheDefaultWouldAccept()
    {
        // Arrange
        string[] candidates = { "abcd" };

        // Act
        string? withDefault = candidates.ClosestMatch("abxy");
        string? withHighThreshold = candidates.ClosestMatch("abxy", 0.9);

        // Assert
        withDefault.Should().Be("abcd");
        withHighThreshold.Should().BeNull();
    }

    [Fact]
    public void ClosestMatchWithThreshold_WhenThresholdIsZero_ShouldReturnTheFirstCandidateEvenIfUnrelated()
    {
        // Act
        string? result = new[] { "xyz", "uvw" }.ClosestMatch("abc", 0.0);

        // Assert
        result.Should().Be("xyz");
    }

    [Fact]
    public void ClosestMatchWithThreshold_WhenThresholdIsOneAndInputMatchesExactly_ShouldReturnTheCandidate()
    {
        // Act
        string? result = new[] { "stop", "Status" }.ClosestMatch("status", 1.0);

        // Assert
        result.Should().Be("Status");
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    public void ClosestMatchWithThreshold_WhenThresholdIsOutOfRange_ShouldThrowArgumentOutOfRangeException(
        double minSimilarity)
    {
        // Act
        Action act = () => new[] { "a" }.ClosestMatch("a", minSimilarity);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("minSimilarity");
    }

    [Fact]
    public void ClosestMatch_WhenCandidatesAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<string> candidates = null!;

        // Act
        Action act = () => candidates.ClosestMatch("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("candidates");
    }

    [Fact]
    public void ClosestMatch_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { "a" }.ClosestMatch(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("input");
    }

    private static string Lines(params string[] lines)
    {
        return string.Join(Environment.NewLine, lines);
    }

    private static TreeNode Node(string name, params TreeNode[] children)
    {
        return new TreeNode(name, children.ToList());
    }

    private static TreeNode Chain(int length)
    {
        TreeNode root = Node("0");
        TreeNode current = root;
        foreach (int level in Enumerable.Range(1, length - 1))
        {
            TreeNode child = Node(level.ToString(CultureInfo.InvariantCulture));
            current.Children.Add(child);
            current = child;
        }

        return root;
    }

    private sealed record Person(string? Name, int Age);

    private sealed record Product(string Title, decimal Price);

    /// <summary>A class, not a record: a record's generated equality would recurse forever on a cycle.</summary>
    private sealed class TreeNode
    {
        public TreeNode(string name, List<TreeNode> children)
        {
            Name = name;
            Children = children;
        }

        public string Name { get; }

        public List<TreeNode> Children { get; }
    }
}
