using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

// List<T> has instance methods named InsertRange, FindIndex and RemoveAll, so every list below is typed as
// IList<T> (or is a Collection<T>) to make sure the extension methods are the ones under test.
public sealed class ListExtensionsTests
{
    [Fact]
    public void InsertRange_WhenListIsEmptyAndIndexIsZero_ShouldInsertItemsInOrder()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        source.InsertRange(0, new[] { 1, 2, 3 });

        // Assert
        source.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void InsertRange_WhenIndexEqualsCount_ShouldAppend()
    {
        // Arrange
        IList<int> source = new Collection<int> { 1, 2 };

        // Act
        source.InsertRange(2, new[] { 3, 4 });

        // Assert
        source.Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public void InsertRange_WhenIndexIsInTheMiddle_ShouldKeepInsertedOrder()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 4 };

        // Act
        source.InsertRange(1, new[] { 2, 3 });

        // Assert
        source.Should().Equal(1, 2, 3, 4);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void InsertRange_WhenIndexIsOutOfRange_ShouldThrowArgumentOutOfRangeException(int index)
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2 };

        // Act
        Action act = () => source.InsertRange(index, new[] { 9 });

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("index");
    }

    [Fact]
    public void InsertRange_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = null!;

        // Act
        Action act = () => source.InsertRange(0, new[] { 1 });

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void InsertRange_WhenItemsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.InsertRange(0, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("items");
    }

    [Theory]
    [InlineData(3, 2)]
    [InlineData(9, -1)]
    public void FindIndex_WhenCalled_ShouldReturnIndexOfFirstMatchOrMinusOne(int value, int expected)
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2, 3, 3 };

        // Act
        int result = source.FindIndex(x => x == value);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void FindIndex_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = null!;

        // Act
        Action act = () => source.FindIndex(x => x == 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void FindIndex_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.FindIndex(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void AddFirst_WhenCalled_ShouldInsertAtStart()
    {
        // Arrange
        IList<int> source = new List<int> { 2, 3 };

        // Act
        source.AddFirst(1);

        // Assert
        source.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void AddFirst_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = null!;

        // Act
        Action act = () => source.AddFirst(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void AddLast_WhenCalled_ShouldAppend()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2 };

        // Act
        source.AddLast(3);

        // Assert
        source.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void AddLast_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = null!;

        // Act
        Action act = () => source.AddLast(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void InsertAfter_WhenExistingItemFound_ShouldInsertRightAfterIt()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "c" };

        // Act
        source.InsertAfter("a", "b");

        // Assert
        source.Should().Equal("a", "b", "c");
    }

    [Fact]
    public void InsertAfter_WhenExistingItemMissing_ShouldInsertAtStart()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "c" };

        // Act
        source.InsertAfter("x", "b");

        // Assert
        source.Should().Equal("b", "a", "c");
    }

    [Fact]
    public void InsertAfter_WhenSelectorMatches_ShouldInsertAfterFirstMatch()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 5, 5 };

        // Act
        source.InsertAfter(x => x == 5, 9);

        // Assert
        source.Should().Equal(1, 5, 9, 5);
    }

    [Fact]
    public void InsertAfter_WhenSelectorMatchesNothing_ShouldInsertAtStart()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2 };

        // Act
        source.InsertAfter(x => x == 7, 9);

        // Assert
        source.Should().Equal(9, 1, 2);
    }

    [Fact]
    public void InsertAfter_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<string> source = null!;

        // Act
        Action act = () => source.InsertAfter("a", "b");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void InsertAfter_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.InsertAfter((Predicate<int>)null!, 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void InsertBefore_WhenExistingItemFound_ShouldInsertRightBeforeIt()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "c" };

        // Act
        source.InsertBefore("c", "b");

        // Assert
        source.Should().Equal("a", "b", "c");
    }

    [Fact]
    public void InsertBefore_WhenExistingItemMissing_ShouldAppend()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "c" };

        // Act
        source.InsertBefore("x", "b");

        // Assert
        source.Should().Equal("a", "c", "b");
    }

    [Fact]
    public void InsertBefore_WhenSelectorMatches_ShouldInsertBeforeFirstMatch()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 5, 5 };

        // Act
        source.InsertBefore(x => x == 5, 9);

        // Assert
        source.Should().Equal(1, 9, 5, 5);
    }

    [Fact]
    public void InsertBefore_WhenSelectorMatchesNothing_ShouldAppend()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2 };

        // Act
        source.InsertBefore(x => x == 7, 9);

        // Assert
        source.Should().Equal(1, 2, 9);
    }

    [Fact]
    public void InsertBefore_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<string> source = null!;

        // Act
        Action act = () => source.InsertBefore("a", "b");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void InsertBefore_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.InsertBefore((Predicate<int>)null!, 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void ReplaceWhile_WhenItemGiven_ShouldReplaceEveryMatch()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2, 3, 4 };

        // Act
        source.ReplaceWhile(x => x > 2, 0);

        // Assert
        source.Should().Equal(1, 2, 0, 0);
    }

    [Fact]
    public void ReplaceWhile_WhenFactoryGiven_ShouldReplaceEveryMatchUsingCurrentItem()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2, 3 };

        // Act
        source.ReplaceWhile(x => x != 2, x => x * 10);

        // Assert
        source.Should().Equal(10, 2, 30);
    }

    [Fact]
    public void ReplaceWhile_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = null!;

        // Act
        Action act = () => source.ReplaceWhile(x => x > 1, 0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ReplaceWhile_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.ReplaceWhile(null!, 0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void ReplaceWhile_WhenItemFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.ReplaceWhile(x => x > 1, (Func<int, int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("itemFactory");
    }

    [Fact]
    public void ReplaceOne_WhenSelectorAndItemGiven_ShouldReplaceOnlyFirstMatch()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 3, 3 };

        // Act
        source.ReplaceOne(x => x == 3, 0);

        // Assert
        source.Should().Equal(1, 0, 3);
    }

    [Fact]
    public void ReplaceOne_WhenSelectorAndFactoryGiven_ShouldReplaceOnlyFirstMatchUsingCurrentItem()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 3, 3 };

        // Act
        source.ReplaceOne(x => x == 3, x => x * 10);

        // Assert
        source.Should().Equal(1, 30, 3);
    }

    [Fact]
    public void ReplaceOne_WhenSelectorMatchesNothing_ShouldLeaveListUnchanged()
    {
        // Arrange
        IList<int> source = new List<int> { 1, 2 };

        // Act
        source.ReplaceOne(x => x == 9, x => x * 10);

        // Assert
        source.Should().Equal(1, 2);
    }

    [Fact]
    public void ReplaceOne_WhenItemAndReplacementGiven_ShouldReplaceFirstEqualItem()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "b", "b" };

        // Act
        source.ReplaceOne("b", "x");

        // Assert
        source.Should().Equal("a", "x", "b");
    }

    [Fact]
    public void ReplaceOne_WhenItemIsMissing_ShouldLeaveListUnchanged()
    {
        // Arrange
        IList<string> source = new List<string> { "a" };

        // Act
        source.ReplaceOne("z", "x");

        // Assert
        source.Should().Equal("a");
    }

    [Fact]
    public void ReplaceOne_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<string> source = null!;

        // Act
        Action act = () => source.ReplaceOne("a", "b");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ReplaceOne_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.ReplaceOne((Predicate<int>)null!, 0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void ReplaceOne_WhenItemFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.ReplaceOne(x => x == 1, (Func<int, int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("itemFactory");
    }

    [Fact]
    public void MoveItem_WhenItemFound_ShouldMoveItToTargetIndex()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "b", "c", "d" };

        // Act
        bool result = source.MoveItem(x => x == "a", 2);

        // Assert
        result.Should().BeTrue();
        source.Should().Equal("b", "c", "a", "d");
    }

    [Fact]
    public void MoveItem_WhenItemAlreadyAtTarget_ShouldReturnTrueAndLeaveListUnchanged()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "b" };

        // Act
        bool result = source.MoveItem(x => x == "b", 1);

        // Assert
        result.Should().BeTrue();
        source.Should().Equal("a", "b");
    }

    [Fact]
    public void MoveItem_WhenNothingMatches_ShouldReturnFalseAndLeaveListUnchanged()
    {
        // Arrange
        IList<string> source = new List<string> { "a", "b", "c" };

        // Act
        bool result = source.MoveItem(x => x == "z", 0);

        // Assert
        result.Should().BeFalse();
        source.Should().Equal("a", "b", "c");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void MoveItem_WhenTargetIndexIsOutsideList_ShouldThrowArgumentOutOfRangeException(int targetIndex)
    {
        // Arrange
        IList<string> source = new List<string> { "a", "b", "c" };

        // Act
        Action act = () => source.MoveItem(x => x == "a", targetIndex);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("targetIndex");
    }

    [Fact]
    public void MoveItem_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<string> source = null!;

        // Act
        Action act = () => source.MoveItem(x => x == "a", 0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void MoveItem_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<string> source = new List<string> { "a" };

        // Act
        Action act = () => source.MoveItem(null!, 0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void GetOrAdd_WhenNothingMatches_ShouldAddAndReturnNewItem()
    {
        // Arrange
        List<int> source = new List<int> { 1, 2 };

        // Act
        int result = source.GetOrAdd(x => x == 5, () => 5);

        // Assert
        result.Should().Be(5);
        source.Should().Equal(1, 2, 5);
    }

    [Fact]
    public void GetOrAdd_WhenMatchExists_ShouldReturnItWithoutAdding()
    {
        // Arrange
        List<int> source = new List<int> { 1, 2 };
        int factoryCalls = 0;

        // Act
        int result = source.GetOrAdd(x => x == 2, () => ++factoryCalls);

        // Assert
        result.Should().Be(2);
        factoryCalls.Should().Be(0);
        source.Should().Equal(1, 2);
    }

    [Fact]
    public void GetOrAdd_WhenMatchIsZero_ShouldTreatItAsFound()
    {
        // Arrange
        List<int> source = new List<int> { 0, 1 };

        // Act
        int result = source.GetOrAdd(x => x == 0, () => 99);

        // Assert
        result.Should().Be(0);
        source.Should().Equal(0, 1);
    }

    [Fact]
    public void GetOrAdd_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = null!;

        // Act
        Action act = () => source.GetOrAdd(x => x == 1, () => 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void GetOrAdd_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.GetOrAdd(null!, () => 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("selector");
    }

    [Fact]
    public void GetOrAdd_WhenFactoryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.GetOrAdd(x => x == 1, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("factory");
    }

    [Fact]
    public void Deconstruct_WhenSplittingAnEmailAddress_ShouldReturnBothParts()
    {
        // Act
        (string name, string domain) = "john@example.com".Split('@');

        // Assert
        name.Should().Be("john");
        domain.Should().Be("example.com");
    }

    [Fact]
    public void Deconstruct_WhenThreeVariables_ShouldReturnTheFirstThreeItems()
    {
        // Act
        (string year, string month, string day) = "2024-05-17".Split('-');

        // Assert
        year.Should().Be("2024");
        month.Should().Be("05");
        day.Should().Be("17");
    }

    [Fact]
    public void Deconstruct_WhenFourVariables_ShouldReturnTheFirstFourItems()
    {
        // Act
        (int first, int second, int third, int fourth) = new[] { 1, 2, 3, 4 };

        // Assert
        first.Should().Be(1);
        second.Should().Be(2);
        third.Should().Be(3);
        fourth.Should().Be(4);
    }

    [Fact]
    public void Deconstruct_WhenFiveVariables_ShouldReturnTheFirstFiveItems()
    {
        // Act
        (int first, int second, int third, int fourth, int fifth) = new[] { 1, 2, 3, 4, 5 };

        // Assert
        first.Should().Be(1);
        second.Should().Be(2);
        third.Should().Be(3);
        fourth.Should().Be(4);
        fifth.Should().Be(5);
    }

    [Fact]
    public void Deconstruct_WhenListHasExtraItems_ShouldIgnoreThem()
    {
        // Act
        (int first, int second) = new[] { 1, 2, 3, 4, 5, 6 };

        // Assert
        first.Should().Be(1);
        second.Should().Be(2);
    }

    [Fact]
    public void Deconstruct_WhenSourceIsAList_ShouldReturnItems()
    {
        // Arrange
        List<string> source = new List<string> { "a", "b", "c" };

        // Act
        (string first, string second, string third) = source;

        // Assert
        first.Should().Be("a");
        second.Should().Be("b");
        third.Should().Be("c");
    }

    [Fact]
    public void Deconstruct_WhenItemsAreNull_ShouldReturnNulls()
    {
        // Arrange
        IList<string?> source = new List<string?> { null, "b" };

        // Act
        (string? first, string? second) = source;

        // Assert
        first.Should().BeNull();
        second.Should().Be("b");
    }

    [Fact]
    public void Deconstruct_WhenListHasFewerThanTwoItems_ShouldThrowArgumentException()
    {
        // Arrange
        int[] source = { 1 };

        // Act
        Action act = () => source.Deconstruct(out int _, out int _);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void Deconstruct_WhenListHasFewerThanThreeItems_ShouldThrowArgumentException()
    {
        // Arrange
        int[] source = { 1, 2 };

        // Act
        Action act = () => source.Deconstruct(out int _, out int _, out int _);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void Deconstruct_WhenListHasFewerThanFourItems_ShouldThrowArgumentException()
    {
        // Arrange
        int[] source = { 1, 2, 3 };

        // Act
        Action act = () => source.Deconstruct(out int _, out int _, out int _, out int _);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void Deconstruct_WhenListHasFewerThanFiveItems_ShouldThrowArgumentException()
    {
        // Arrange
        int[] source = { 1, 2, 3, 4 };

        // Act
        Action act = () => source.Deconstruct(out int _, out int _, out int _, out int _, out int _);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void Deconstruct_WhenListIsEmpty_ShouldThrowArgumentException()
    {
        // Arrange
        IList<int> source = new List<int>();

        // Act
        Action act = () => source.Deconstruct(out int _, out int _);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source");
    }

    [Fact]
    public void Deconstruct_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string[] source = null!;

        // Act
        Action act = () => source.Deconstruct(out string _, out string _);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void Deconstruct_WhenSourceIsNullForFiveVariables_ShouldThrowArgumentNullException()
    {
        // Arrange
        IList<int> source = null!;

        // Act
        Action act = () => source.Deconstruct(out int _, out int _, out int _, out int _, out int _);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }
}
