using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class CollectionInitializerExtensionsTests
{
    [Fact]
    public void Add_WhenStackUsesInitializer_ShouldPushInOrderSoLastItemIsOnTop()
    {
        // Act
        Stack<int> stack = new Stack<int> { 1, 2, 3 };

        // Assert
        stack.Pop().Should().Be(3);
        stack.Pop().Should().Be(2);
        stack.Pop().Should().Be(1);
    }

    [Fact]
    public void Add_WhenQueueUsesInitializer_ShouldEnqueueInOrderSoFirstItemDequeuesFirst()
    {
        // Act
        Queue<string> queue = new Queue<string> { "a", "b" };

        // Assert
        queue.Dequeue().Should().Be("a");
        queue.Dequeue().Should().Be("b");
    }

    [Fact]
    public void Add_WhenLinkedListUsesInitializer_ShouldAppendInOrder()
    {
        // Act
        LinkedList<string> list = new LinkedList<string> { "a", "b" };

        // Assert
        list.Should().Equal("a", "b");
        list.Last!.Value.Should().Be("b");
    }

    [Fact]
    public void Add_WhenConcurrentQueueUsesInitializer_ShouldEnqueueInOrder()
    {
        // Act
        ConcurrentQueue<int> queue = new ConcurrentQueue<int> { 1, 2 };

        // Assert
        queue.Should().Equal(1, 2);
    }

    [Fact]
    public void Add_WhenConcurrentStackUsesInitializer_ShouldPushSoLastItemIsOnTop()
    {
        // Act
        ConcurrentStack<int> stack = new ConcurrentStack<int> { 1, 2 };

        // Assert
        stack.TryPeek(out int top).Should().BeTrue();
        top.Should().Be(2);
    }

    [Fact]
    public void Add_WhenDictionaryInitializerUsesTuples_ShouldAddEachEntry()
    {
        // Act
        Dictionary<string, int> ports = new Dictionary<string, int> { ("http", 80), ("https", 443) };

        // Assert
        ports.Should().Equal(new Dictionary<string, int> { ["http"] = 80, ["https"] = 443 });
    }

    [Fact]
    public void Add_WhenDictionaryTupleKeyIsDuplicate_ShouldThrowLikeAddDoes()
    {
        // Act
        Action act = () => new Dictionary<string, int> { ("a", 1), ("a", 2) };

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Add_WhenListInitializerContainsASequence_ShouldSpreadItsItems()
    {
        // Arrange
        int[] middle = { 2, 3 };

        // Act
        List<int> list = new List<int> { 1, middle, 4 };

        // Assert
        list.Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public void Add_WhenInitializerContainsAnEmptySequence_ShouldAddNothing()
    {
        // Act
        HashSet<string> set = new HashSet<string> { "a", Array.Empty<string>() };

        // Assert
        set.Should().Equal("a");
    }

    [Fact]
    public void Add_WhenElementTypeIsObject_ShouldKeepInstanceAddSoTheSequenceIsOneItem()
    {
        // Arrange
        List<int> inner = new List<int> { 1, 2 };

        // Act
        List<object> list = new List<object> { inner };

        // Assert
        list.Should().ContainSingle().Which.Should().BeSameAs(inner);
    }

    [Fact]
    public void Add_WhenStackIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Stack<int> stack = null!;

        // Act
        Action act = () => stack.Add(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("stack");
    }

    [Fact]
    public void Add_WhenQueueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Queue<int> queue = null!;

        // Act
        Action act = () => queue.Add(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("queue");
    }

    [Fact]
    public void Add_WhenLinkedListIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        LinkedList<int> list = null!;

        // Act
        Action act = () => list.Add(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("list");
    }

    [Fact]
    public void Add_WhenConcurrentQueueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ConcurrentQueue<int> queue = null!;

        // Act
        Action act = () => queue.Add(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("queue");
    }

    [Fact]
    public void Add_WhenConcurrentStackIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ConcurrentStack<int> stack = null!;

        // Act
        Action act = () => stack.Add(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("stack");
    }

    [Fact]
    public void Add_WhenDictionaryIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IDictionary<string, int> dictionary = null!;

        // Act
        Action act = () => dictionary.Add(("a", 1));

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("dictionary");
    }

    [Fact]
    public void Add_WhenCollectionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        ICollection<int> collection = null!;

        // Act
        Action act = () => collection.Add(new[] { 1 });

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("collection");
    }

    [Fact]
    public void Add_WhenItemsIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> items = null!;

        // Act
        Action act = () => new List<int>().Add(items);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("items");
    }
}
