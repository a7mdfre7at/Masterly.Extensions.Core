using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableQueryingTests
{
    private sealed record StockLine(string? Sku, int OnHand);

    private sealed record OrderLine(string? Sku, int Ordered);

    [Fact]
    public void WithIndex_WhenEnumerated_ShouldPairEachItemWithItsPosition()
    {
        // Act
        List<(string Item, int Index)> result = new[] { "a", "b", "c" }.WithIndex().ToList();

        // Assert
        result.Should().Equal(("a", 0), ("b", 1), ("c", 2));
    }

    [Fact]
    public void WithIndex_WhenUsedInForeachWithDeconstruction_ShouldCompileAndYieldIndexes()
    {
        // Arrange
        List<string> seen = new List<string>();

        // Act
        foreach ((string item, int index) in new[] { "x", "y" }.WithIndex())
        {
            seen.Add($"{index}:{item}");
        }

        // Assert
        seen.Should().Equal("0:x", "1:y");
    }

    [Fact]
    public void WithIndex_WhenSequenceIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<(int Item, int Index)> result = Array.Empty<int>().WithIndex();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void WithIndex_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.WithIndex();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void WithIndex_WhenNotEnumerated_ShouldNotTouchTheSource()
    {
        // Arrange
        bool enumerated = false;
        IEnumerable<int> source = Track(() => enumerated = true);

        // Act
        IEnumerable<(int Item, int Index)> result = source.WithIndex();

        // Assert
        enumerated.Should().BeFalse();
        result.Should().HaveCount(1);
        enumerated.Should().BeTrue();
    }

    [Fact]
    public void None_WhenSequenceIsEmpty_ShouldReturnTrue()
    {
        // Act
        bool result = Array.Empty<int>().None();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void None_WhenSequenceHasItems_ShouldReturnFalse()
    {
        // Act
        bool result = new[] { 1 }.None();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(new[] { 1, 3, 5 }, true)]
    [InlineData(new[] { 1, 2, 5 }, false)]
    [InlineData(new int[0], true)]
    public void None_WithPredicate_ShouldBeTrueOnlyWhenNoItemMatches(int[] source, bool expected)
    {
        // Act
        bool result = source.None(item => item % 2 == 0);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void None_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.None();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void None_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, bool> predicate = null!;

        // Act
        Action act = () => new[] { 1 }.None(predicate);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void TakeUntil_WhenAnItemMatches_ShouldIncludeTheMatchingItemAndStop()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2, 3, 4, 5 }.TakeUntil(item => item == 3);

        // Assert
        result.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void TakeUntil_WhenNoItemMatches_ShouldYieldTheWholeSequence()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2 }.TakeUntil(item => item > 10);

        // Assert
        result.Should().Equal(1, 2);
    }

    [Fact]
    public void TakeUntil_WhenFirstItemMatches_ShouldYieldOnlyThatItem()
    {
        // Act
        IEnumerable<int> result = new[] { 9, 1, 2 }.TakeUntil(item => item == 9);

        // Assert
        result.Should().Equal(9);
    }

    [Fact]
    public void TakeUntil_WhenSequenceIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = Array.Empty<int>().TakeUntil(item => true);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void TakeUntil_WhenMatchFound_ShouldNotReadPastIt()
    {
        // Arrange
        int read = 0;
        IEnumerable<int> source = CountReads(new[] { 1, 2, 3, 4 }, () => read++);

        // Act
        source.TakeUntil(item => item == 2).ToList();

        // Assert
        read.Should().Be(2);
    }

    [Fact]
    public void TakeUntil_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.TakeUntil(item => true);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void TakeUntil_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, bool> predicate = null!;

        // Act
        Action act = () => new[] { 1 }.TakeUntil(predicate);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void SkipUntil_WhenAnItemMatches_ShouldStartWithTheMatchingItem()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2, 3, 4, 5 }.SkipUntil(item => item == 3);

        // Assert
        result.Should().Equal(3, 4, 5);
    }

    [Fact]
    public void SkipUntil_WhenNoItemMatches_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2 }.SkipUntil(item => item > 10);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void SkipUntil_WhenLaterItemsWouldNotMatch_ShouldStillYieldThem()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 5, 2, 6, 1 }.SkipUntil(item => item == 5);

        // Assert
        result.Should().Equal(5, 2, 6, 1);
    }

    [Fact]
    public void SkipUntil_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.SkipUntil(item => true);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void SkipUntil_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, bool> predicate = null!;

        // Act
        Action act = () => new[] { 1 }.SkipUntil(predicate);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void Interleave_WhenSequencesHaveEqualLength_ShouldAlternate()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 3, 5 }.Interleave(new[] { 2, 4, 6 });

        // Assert
        result.Should().Equal(1, 2, 3, 4, 5, 6);
    }

    [Fact]
    public void Interleave_WhenASequenceIsShorter_ShouldDropItOutAndContinueWithTheRest()
    {
        // Act
        IEnumerable<string> result = new[] { "a1", "a2", "a3" }.Interleave(new[] { "b1" }, new[] { "c1", "c2" });

        // Assert
        result.Should().Equal("a1", "b1", "c1", "a2", "c2", "a3");
    }

    [Fact]
    public void Interleave_WhenNoOthersGiven_ShouldYieldTheSource()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2 }.Interleave();

        // Assert
        result.Should().Equal(1, 2);
    }

    [Fact]
    public void Interleave_WhenAllSequencesAreEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = Array.Empty<int>().Interleave(Array.Empty<int>());

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Interleave_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Interleave(new[] { 1 });

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Interleave_WhenOthersIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int>[] others = null!;

        // Act
        Action act = () => new[] { 1 }.Interleave(others);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("others");
    }

    [Fact]
    public void Interleave_WhenOneOfTheOthersIsNull_ShouldThrowAtCallTime()
    {
        // Arrange
        IEnumerable<int> other = null!;

        // Act
        Action act = () => new[] { 1 }.Interleave(new[] { 2 }, other);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("others");
    }

    [Fact]
    public void FullOuterJoin_WhenKeysMatchOnBothSides_ShouldPairAndIncludeUnmatchedRows()
    {
        // Arrange
        StockLine[] stock = { new StockLine("A", 5), new StockLine("B", 2) };
        OrderLine[] orders = { new OrderLine("B", 1), new OrderLine("C", 7) };

        // Act
        List<(string? Sku, int OnHand, int Ordered)> result = stock
            .FullOuterJoin(orders, s => s.Sku, o => o.Sku, (s, o, sku) => (sku, s?.OnHand ?? 0, o?.Ordered ?? 0))
            .ToList();

        // Assert
        result.Should().Equal(("A", 5, 0), ("B", 2, 1), ("C", 0, 7));
    }

    [Fact]
    public void FullOuterJoin_WhenAnOuterKeyMatchesSeveralInnerRows_ShouldPairItWithEachInInnerOrder()
    {
        // Arrange
        int[] outer = { 1 };
        string[] inner = { "1-a", "2", "1-b" };

        // Act
        List<string> result = outer
            .FullOuterJoin(inner, o => o, i => int.Parse(i.Substring(0, 1)), (o, i, key) => $"{o}:{i}:{key}")
            .ToList();

        // Assert
        result.Should().Equal("1:1-a:1", "1:1-b:1", "0:2:2");
    }

    [Fact]
    public void FullOuterJoin_WhenKeysAreNull_ShouldMatchNullWithNull()
    {
        // Arrange
        StockLine[] stock = { new StockLine(null, 3) };
        OrderLine[] orders = { new OrderLine(null, 4) };

        // Act
        List<(int OnHand, int Ordered)> result = stock
            .FullOuterJoin(orders, s => s.Sku, o => o.Sku, (s, o, _) => (s?.OnHand ?? 0, o?.Ordered ?? 0))
            .ToList();

        // Assert
        result.Should().Equal((3, 4));
    }

    [Fact]
    public void FullOuterJoin_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        List<string> result = new[] { "a" }
            .FullOuterJoin(new[] { "A" }, o => o, i => i, (o, i, _) => $"{o}{i}", StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Assert
        result.Should().Equal("aA");
    }

    [Fact]
    public void FullOuterJoin_WhenBothSidesAreEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = Array.Empty<int>()
            .FullOuterJoin(Array.Empty<int>(), o => o, i => i, (o, i, _) => o + i);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void FullOuterJoin_WhenAnArgumentIsNull_ShouldThrowAtCallTime()
    {
        // Arrange
        IEnumerable<int> inner = null!;

        // Act
        Action act = () => new[] { 1 }.FullOuterJoin(inner, o => o, i => i, (o, i, _) => o + i);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("inner");
    }

    [Theory]
    [InlineData(new int[0], true)]
    [InlineData(new[] { 7 }, true)]
    [InlineData(new[] { 1, 2, 2, 5 }, true)]
    [InlineData(new[] { 1, 3, 2 }, false)]
    public void IsSorted_ShouldBeTrueOnlyForNonDecreasingSequences(int[] source, bool expected)
    {
        // Act
        bool result = source.IsSorted();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsSorted_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        bool result = new[] { "a", "B", "c" }.IsSorted(StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsSorted_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.IsSorted();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData(new[] { "a", "bb", "cc" }, true)]
    [InlineData(new[] { "bb", "a", "ccc" }, false)]
    public void IsSortedBy_ShouldBeTrueOnlyWhenKeysAreNonDecreasing(string[] source, bool expected)
    {
        // Act
        bool result = source.IsSortedBy(text => text.Length);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsSortedBy_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        bool result = new[] { 3, 2, 1 }.IsSortedBy(item => item, Comparer<int>.Create((x, y) => y.CompareTo(x)));

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsSortedBy_WhenKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> keySelector = null!;

        // Act
        Action act = () => new[] { 1 }.IsSortedBy(keySelector);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("keySelector");
    }

    [Fact]
    public void Frequencies_WhenItemsRepeat_ShouldCountThemInFirstSeenOrder()
    {
        // Act
        Dictionary<char, int> result = "hello".Frequencies();

        // Assert
        result.Keys.Should().Equal('h', 'e', 'l', 'o');
        result['l'].Should().Be(2);
        result['h'].Should().Be(1);
    }

    [Fact]
    public void Frequencies_WhenKeySelectorGiven_ShouldCountByKey()
    {
        // Act
        Dictionary<int, int> result = new[] { "a", "bb", "cc", "d" }.Frequencies(text => text.Length);

        // Assert
        result.Should().Equal(new Dictionary<int, int> { [1] = 2, [2] = 2 });
    }

    [Fact]
    public void Frequencies_WhenComparerGiven_ShouldMergeEquivalentKeys()
    {
        // Act
        Dictionary<string, int> result = new[] { "a", "A" }.Frequencies(text => text, StringComparer.OrdinalIgnoreCase);

        // Assert
        result.Should().HaveCount(1);
        result["a"].Should().Be(2);
    }

    [Fact]
    public void Frequencies_WhenSequenceIsEmpty_ShouldReturnEmptyDictionary()
    {
        // Act
        Dictionary<int, int> result = Array.Empty<int>().Frequencies();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Frequencies_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Frequencies();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Frequencies_WhenKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> keySelector = null!;

        // Act
        Action act = () => new[] { 1 }.Frequencies(keySelector);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("keySelector");
    }

    [Fact]
    public void Flatten_WhenNested_ShouldYieldEveryInnerItemInOrder()
    {
        // Act
        IEnumerable<int> result = new[] { new[] { 1, 2 }, Array.Empty<int>(), new[] { 3 } }.Flatten();

        // Assert
        result.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Flatten_WhenCalledOnListOfLists_ShouldInferTheItemType()
    {
        // Arrange
        List<List<string>> source = new List<List<string>> { new List<string> { "a" }, new List<string> { "b" } };

        // Act
        IEnumerable<string> result = source.Flatten();

        // Assert
        result.Should().Equal("a", "b");
    }

    [Fact]
    public void Flatten_WhenOuterIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = Array.Empty<int[]>().Flatten();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Flatten_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int[]> source = null!;

        // Act
        Action act = () => source.Flatten();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void JoinWith_WhenGivenStringSeparator_ShouldFormatInvariantly()
    {
        // Act
        string result = new object?[] { 1.5, null, new DateTime(2024, 5, 17), "x" }.JoinWith(", ");

        // Assert
        result.Should().Be("1.5, , 05/17/2024 00:00:00, x");
    }

    [Fact]
    public void JoinWith_WhenGivenCharSeparator_ShouldJoinWithIt()
    {
        // Act
        string result = new[] { 3, 7, 12 }.JoinWith(',');

        // Assert
        result.Should().Be("3,7,12");
    }

    [Fact]
    public void JoinWith_WhenCultureUsesCommaDecimals_ShouldStillUseInvariantFormat()
    {
        // Arrange
        using CultureScope _ = new CultureScope("de-DE");

        // Act
        string result = new[] { 1.5, 2.25 }.JoinWith(";");

        // Assert
        result.Should().Be("1.5;2.25");
    }

    [Fact]
    public void JoinWith_WhenSequenceIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string result = Array.Empty<int>().JoinWith(", ");

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void JoinWith_WhenSeparatorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string separator = null!;

        // Act
        Action act = () => new[] { 1 }.JoinWith(separator);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("separator");
    }

    [Fact]
    public void JoinWith_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.JoinWith(',');

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void MinMax_WhenSequenceHasItems_ShouldReturnBothExtremesInOnePass()
    {
        // Arrange
        int read = 0;
        IEnumerable<int> source = CountReads(new[] { 4, 9, -2, 7 }, () => read++);

        // Act
        (int min, int max) = source.MinMax();

        // Assert
        min.Should().Be(-2);
        max.Should().Be(9);
        read.Should().Be(4);
    }

    [Fact]
    public void MinMax_WhenSequenceHasOneItem_ShouldReturnItTwice()
    {
        // Act
        (int Min, int Max) result = new[] { 5 }.MinMax();

        // Assert
        result.Should().Be((5, 5));
    }

    [Fact]
    public void MinMax_WhenComparerGiven_ShouldUseIt()
    {
        // Act
        IComparer<string> byLength = Comparer<string>.Create((x, y) => x.Length - y.Length);
        (string Min, string Max) result = new[] { "bb", "a", "ccc" }.MinMax(byLength);

        // Assert
        result.Should().Be(("a", "ccc"));
    }

    [Fact]
    public void MinMax_WhenSequenceIsEmpty_ShouldThrowInvalidOperationException()
    {
        // Act
        Action act = () => Array.Empty<int>().MinMax();

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("Sequence contains no elements*");
    }

    [Fact]
    public void MinMax_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.MinMax();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void InRandomOrder_WhenSeeded_ShouldBeDeterministicAndKeepEveryItem()
    {
        // Arrange
        int[] source = Enumerable.Range(1, 20).ToArray();

        // Act
        List<int> first = source.InRandomOrder(new Random(42)).ToList();
        List<int> second = source.InRandomOrder(new Random(42)).ToList();

        // Assert
        first.Should().Equal(second);
        first.Should().BeEquivalentTo(source);
        first.Should().NotEqual(source);
    }

    [Fact]
    public void InRandomOrder_WhenEnumerated_ShouldNotChangeTheSource()
    {
        // Arrange
        int[] source = { 1, 2, 3, 4, 5, 6, 7, 8 };

        // Act
        source.InRandomOrder(new Random(7)).ToList();

        // Assert
        source.Should().Equal(1, 2, 3, 4, 5, 6, 7, 8);
    }

    [Fact]
    public void InRandomOrder_WhenSequenceIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = Array.Empty<int>().InRandomOrder(new Random(1));

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void InRandomOrder_WhenNotEnumerated_ShouldNotTouchTheSource()
    {
        // Arrange
        bool enumerated = false;
        IEnumerable<int> source = Track(() => enumerated = true);

        // Act
        source.InRandomOrder(new Random(1));

        // Assert
        enumerated.Should().BeFalse();
    }

    [Fact]
    public void InRandomOrder_WhenRandomIsNull_ShouldThrowAtCallTime()
    {
        // Arrange
        Random random = null!;

        // Act
        Action act = () => new[] { 1 }.InRandomOrder(random);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("random");
    }

    [Fact]
    public void InRandomOrder_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.InRandomOrder(new Random(1));

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Interleave_WhenEnumerationStopsEarly_ShouldDisposeEverySequence()
    {
        // Arrange
        List<string> disposed = new List<string>();
        IEnumerable<int> first = Tracked(new[] { 1, 3 }, () => disposed.Add("first"));
        IEnumerable<int> second = Tracked(new[] { 2, 4 }, () => disposed.Add("second"));

        // Act
        List<int> result = first.Interleave(second).Take(2).ToList();

        // Assert
        result.Should().Equal(1, 2);
        disposed.Should().BeEquivalentTo("first", "second");
    }

    [Fact]
    public void Flatten_WhenAnInnerSequenceIsNull_ShouldSkipIt()
    {
        // Arrange
        IEnumerable<int>[] source = { new[] { 1, 2 }, null!, new[] { 3 } };

        // Act
        IEnumerable<int> result = source.Flatten();

        // Assert
        result.Should().Equal(1, 2, 3);
    }

    private static IEnumerable<int> Track(Action onEnumerated)
    {
        onEnumerated();
        yield return 1;
    }

    private static IEnumerable<int> CountReads(IEnumerable<int> source, Action onRead)
    {
        foreach (int item in source)
        {
            onRead();
            yield return item;
        }
    }

    private static IEnumerable<int> Tracked(IEnumerable<int> items, Action onDispose)
    {
        try
        {
            foreach (int item in items)
            {
                yield return item;
            }
        }
        finally
        {
            onDispose();
        }
    }
}
