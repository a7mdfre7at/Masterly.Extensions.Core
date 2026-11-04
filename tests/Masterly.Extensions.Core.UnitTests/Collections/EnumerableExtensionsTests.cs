using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

internal sealed class HtmlRow
{
    public string? Name { get; set; }

    public int Age { get; set; }

    public string this[int index] => index.ToString(CultureInfo.InvariantCulture);
}

public sealed class EnumerableExtensionsTests
{
    [Fact]
    public void Union_WhenItemIsNew_ShouldAppendIt()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2 }.Union(3);

        // Assert
        result.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Union_WhenItemExists_ShouldKeepDistinctItems()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2, 2 }.Union(2);

        // Assert
        result.Should().Equal(1, 2);
    }

    [Fact]
    public void Union_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Union(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void IsEmpty_WhenSequenceHasNoItems_ShouldReturnTrue()
    {
        // Act
        bool result = Enumerable.Empty<int>().IsEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_WhenSequenceHasItems_ShouldReturnFalse()
    {
        // Act
        bool result = new[] { 1 }.IsEmpty();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsEmpty_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.IsEmpty();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Split_WhenSizeDoesNotDivideLength_ShouldMakeLastChunkSmaller()
    {
        // Act
        List<int[]> result = new[] { 1, 2, 3 }.Split(2).Select(chunk => chunk.ToArray()).ToList();

        // Assert
        result.Should().HaveCount(2);
        result[0].Should().Equal(1, 2);
        result[1].Should().Equal(3);
    }

    [Fact]
    public void Split_WhenSizeDividesLength_ShouldMakeEqualChunks()
    {
        // Act
        List<int[]> result = new[] { 1, 2, 3, 4 }.Split(2).Select(chunk => chunk.ToArray()).ToList();

        // Assert
        result.Should().HaveCount(2);
        result[1].Should().Equal(3, 4);
    }

    [Fact]
    public void Split_WhenArrayIsEmpty_ShouldReturnNoChunks()
    {
        // Act
        IEnumerable<IEnumerable<int>> result = Array.Empty<int>().Split(3);

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Split_WhenSizeIsNotPositive_ShouldThrowImmediatelyInsteadOfLoopingForever(int size)
    {
        // Act (not enumerated: validation must be eager)
        Action act = () => new[] { 1, 2, 3 }.Split(size);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("size");
    }

    [Fact]
    public void Split_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        int[] source = null!;

        // Act
        Action act = () => source.Split(2);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3 }, new[] { 9, 3 }, true)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 8, 9 }, false)]
    [InlineData(new int[0], new[] { 1 }, false)]
    [InlineData(new[] { 1 }, new int[0], false)]
    public void MatchAny_WhenCalled_ShouldReturnWhetherAnyItemIsShared(int[] source, int[] target, bool expected)
    {
        // Act
        bool result = source.MatchAny(target);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MatchAny_WhenTargetContainsNull_ShouldStillMatchOtherItems()
    {
        // Act
        bool result = new string?[] { "a" }.MatchAny(null, "a");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MatchAny_WhenBothContainNull_ShouldMatchNull()
    {
        // Act
        bool result = new string?[] { "a", null }.MatchAny(null, "b");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MatchAny_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        bool result = new[] { "Apple" }.MatchAny(new[] { "APPLE" }, StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MatchAny_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.MatchAny((int[])null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Fact]
    public void MatchAny_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.MatchAny(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData(new[] { 1, 1 }, new[] { 1, 2 }, false)]
    [InlineData(new[] { 1, 2, 2 }, new[] { 2, 1, 2 }, true)]
    [InlineData(new[] { 1, 2 }, new[] { 2, 1 }, true)]
    [InlineData(new[] { 1, 2 }, new[] { 1, 2, 2 }, false)]
    [InlineData(new[] { 1, 2, 2 }, new[] { 1, 2 }, false)]
    [InlineData(new int[0], new int[0], true)]
    public void MatchAll_WhenCalled_ShouldCompareItemsWithCountsInAnyOrder(int[] source, int[] target, bool expected)
    {
        // Act
        bool result = source.MatchAll(target);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MatchAll_WhenSourceHasDuplicateAndTargetHasOtherItem_ShouldReturnFalse()
    {
        // Act
        bool result = new[] { 1, 1 }.MatchAll(1, 2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void MatchAll_WhenSameItemsWithSameCountsInOtherOrder_ShouldReturnTrue()
    {
        // Act
        bool result = new[] { 1, 2, 2 }.MatchAll(2, 1, 2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MatchAll_WhenBothContainNulls_ShouldCountNulls()
    {
        // Act
        bool same = new string?[] { null, "a", null }.MatchAll("a", null, null);
        bool different = new string?[] { null, "a" }.MatchAll("a", null, null);

        // Assert
        same.Should().BeTrue();
        different.Should().BeFalse();
    }

    [Fact]
    public void MatchAll_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        bool result = new[] { "a", "B" }.MatchAll(new[] { "b", "A" }, StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MatchAll_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.MatchAll((int[])null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Fact]
    public void MatchAll_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.MatchAll(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData(new[] { 1, 2 }, new[] { 1, 2, 3 }, true)]
    [InlineData(new[] { 1, 4 }, new[] { 1, 2, 3 }, false)]
    [InlineData(new int[0], new[] { 1 }, true)]
    public void AllIn_WhenCalled_ShouldCheckEverySourceItemIsInTarget(int[] source, int[] target, bool expected)
    {
        // Act
        bool result = source.AllIn(target);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void AllIn_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        bool result = new[] { "A" }.AllIn(new[] { "a", "b" }, StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void AllIn_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.AllIn((int[])null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Fact]
    public void AllIn_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.AllIn(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3 }, new[] { 3, 1 }, true)]
    [InlineData(new[] { 1, 2, 3 }, new[] { 3, 4 }, false)]
    [InlineData(new[] { 1 }, new int[0], true)]
    public void ContainsAll_WhenCalled_ShouldCheckEveryTargetItemIsInSource(int[] source, int[] target, bool expected)
    {
        // Act
        bool result = source.ContainsAll(target);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ContainsAll_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        bool result = new[] { "a", "b" }.ContainsAll(new[] { "B" }, StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ContainsAll_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new[] { 1 }.ContainsAll((int[])null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Fact]
    public void ContainsAll_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.ContainsAll(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToHtmlTable_WhenCalled_ShouldRenderHeaderAndRowsSkippingIndexers()
    {
        // Arrange
        HtmlRow[] rows = { new HtmlRow { Name = "Ahmad", Age = 30 } };

        // Act
        string result = rows.ToHtmlTable();

        // Assert
        result.Should().Be(
            "<table><thead><tr><th>Name</th><th>Age</th></tr></thead>"
            + "<tbody><tr><td>Ahmad</td><td>30</td></tr></tbody></table>");
    }

    [Fact]
    public void ToHtmlTable_WhenValuesContainHtml_ShouldEncodeThem()
    {
        // Arrange
        HtmlRow[] rows = { new HtmlRow { Name = "<script>alert('x')</script>", Age = 1 } };

        // Act
        string result = rows.ToHtmlTable();

        // Assert
        result.Should().Contain("<td>&lt;script&gt;alert(&#39;x&#39;)&lt;/script&gt;</td>");
        result.Should().NotContain("<script>");
    }

    [Fact]
    public void ToHtmlTable_WhenValueIsNull_ShouldRenderEmptyCell()
    {
        // Arrange
        HtmlRow[] rows = { new HtmlRow { Name = null, Age = 1 } };

        // Act
        string result = rows.ToHtmlTable();

        // Assert
        result.Should().Contain("<tr><td></td><td>1</td></tr>");
    }

    [Fact]
    public void ToHtmlTable_WhenSourceIsEmpty_ShouldRenderOnlyHeader()
    {
        // Act
        string result = Array.Empty<HtmlRow>().ToHtmlTable();

        // Assert
        result.Should().Be("<table><thead><tr><th>Name</th><th>Age</th></tr></thead><tbody></tbody></table>");
    }

    [Fact]
    public void ToHtmlTable_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<HtmlRow> source = null!;

        // Act
        Action act = () => source.ToHtmlTable();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }
}
