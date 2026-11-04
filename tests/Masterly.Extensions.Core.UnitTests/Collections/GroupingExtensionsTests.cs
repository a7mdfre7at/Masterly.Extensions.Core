using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class GroupingExtensionsTests
{
    private sealed record Order(string Status, decimal Amount);

    [Fact]
    public void Deconstruct_WhenUsedInForeachOverGroupBy_ShouldExposeKeyAndItems()
    {
        // Arrange
        Order[] orders =
        {
            new Order("Open", 10m),
            new Order("Shipped", 20m),
            new Order("Open", 5m),
        };
        Dictionary<string, decimal> totals = new Dictionary<string, decimal>();

        // Act
        foreach ((string status, IEnumerable<Order> group) in orders.GroupBy(o => o.Status))
        {
            totals[status] = group.Sum(o => o.Amount);
        }

        // Assert
        totals.Should().Equal(new Dictionary<string, decimal> { ["Open"] = 15m, ["Shipped"] = 20m });
    }

    [Fact]
    public void Deconstruct_WhenWrittenWithVar_ShouldCompileAsShownInTheReadme()
    {
        // Arrange
        List<string> seen = new List<string>();

        // Act
#pragma warning disable IDE0008 // The README shows the var form; this test proves it compiles.
        foreach (var (length, words) in new[] { "a", "bb", "cc" }.GroupBy(word => word.Length))
        {
            seen.Add($"{length}:{string.Join(",", words)}");
        }
#pragma warning restore IDE0008

        // Assert
        seen.Should().Equal("1:a", "2:bb,cc");
    }

    [Fact]
    public void Deconstruct_WhenCalledDirectly_ShouldReturnTheGroupItself()
    {
        // Arrange
        IGrouping<bool, int> grouping = new[] { 1, 2, 3 }.GroupBy(_ => true).Single();

        // Act
        (bool key, IEnumerable<int> items) = grouping;

        // Assert
        key.Should().BeTrue();
        items.Should().BeSameAs(grouping);
    }

    [Fact]
    public void Deconstruct_WhenGroupingIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IGrouping<int, int> grouping = null!;

        // Act
        Action act = () => grouping.Deconstruct(out int _, out IEnumerable<int> _);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("grouping");
    }
}
