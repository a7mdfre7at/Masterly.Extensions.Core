using System.Collections.Concurrent;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <summary>
/// <c>Add</c> extension methods that make C# collection-initializer syntax (<c>new T { a, b }</c>) work on
/// collections that have no public <c>Add</c>, and let initializers take tuples or whole sequences.
/// The compiler binds each initializer element to any accessible <c>Add</c>, including these.
/// </summary>
/// <example>
/// <code>
/// Stack&lt;int&gt; stack = new Stack&lt;int&gt; { 1, 2, 3 };                    // 3 is on top
/// LinkedList&lt;string&gt; list = new LinkedList&lt;string&gt; { "a", "b" };
/// Dictionary&lt;string, int&gt; ports = new Dictionary&lt;string, int&gt; { ("http", 80), ("https", 443) };
/// List&lt;int&gt; all = new List&lt;int&gt; { 0, existingIds, 999 };              // spreads existingIds
/// </code>
/// </example>
public static class CollectionInitializerExtensions
{
    /// <summary>
    /// Pushes the item, so <c>new Stack&lt;T&gt; { a, b, c }</c> compiles and leaves <c>c</c> on top.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="stack">The stack.</param>
    /// <param name="item">The item to push.</param>
    /// <exception cref="ArgumentNullException"><paramref name="stack"/> is <c>null</c>.</exception>
    public static void Add<T>(this Stack<T> stack, T item)
    {
        Check.NotNull(stack);

        stack.Push(item);
    }

    /// <summary>
    /// Enqueues the item, so <c>new Queue&lt;T&gt; { a, b, c }</c> compiles and dequeues <c>a</c> first.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="queue">The queue.</param>
    /// <param name="item">The item to enqueue.</param>
    /// <exception cref="ArgumentNullException"><paramref name="queue"/> is <c>null</c>.</exception>
    public static void Add<T>(this Queue<T> queue, T item)
    {
        Check.NotNull(queue);

        queue.Enqueue(item);
    }

    /// <summary>
    /// Appends the item, so <c>new LinkedList&lt;T&gt; { a, b, c }</c> compiles
    /// (<see cref="LinkedList{T}"/> implements <c>ICollection&lt;T&gt;.Add</c> only explicitly).
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="list">The linked list.</param>
    /// <param name="item">The item to append.</param>
    /// <exception cref="ArgumentNullException"><paramref name="list"/> is <c>null</c>.</exception>
    public static void Add<T>(this LinkedList<T> list, T item)
    {
        Check.NotNull(list);

        list.AddLast(item);
    }

    /// <summary>
    /// Enqueues the item, so <c>new ConcurrentQueue&lt;T&gt; { a, b, c }</c> compiles.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="queue">The queue.</param>
    /// <param name="item">The item to enqueue.</param>
    /// <exception cref="ArgumentNullException"><paramref name="queue"/> is <c>null</c>.</exception>
    public static void Add<T>(this ConcurrentQueue<T> queue, T item)
    {
        Check.NotNull(queue);

        queue.Enqueue(item);
    }

    /// <summary>
    /// Pushes the item, so <c>new ConcurrentStack&lt;T&gt; { a, b, c }</c> compiles and leaves <c>c</c> on top.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="stack">The stack.</param>
    /// <param name="item">The item to push.</param>
    /// <exception cref="ArgumentNullException"><paramref name="stack"/> is <c>null</c>.</exception>
    public static void Add<T>(this ConcurrentStack<T> stack, T item)
    {
        Check.NotNull(stack);

        stack.Push(item);
    }

    /// <summary>
    /// Adds a (key, value) tuple, so <c>new Dictionary&lt;string, int&gt; { ("a", 1), ("b", 2) }</c> compiles.
    /// A duplicate key throws, exactly like <c>Add(key, value)</c>.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="dictionary">The dictionary.</param>
    /// <param name="entry">The key and value to add.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dictionary"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The key is already present.</exception>
    public static void Add<TKey, TValue>(this IDictionary<TKey, TValue> dictionary, (TKey Key, TValue Value) entry)
    {
        Check.NotNull(dictionary);

        dictionary.Add(entry.Key, entry.Value);
    }

    /// <summary>
    /// Appends every item of <paramref name="items"/> — a "spread" for initializers:
    /// <c>new List&lt;int&gt; { 1, 2, otherList }</c> adds each item of <c>otherList</c>.
    /// The instance <c>Add(T)</c> always wins when the element is itself a <typeparamref name="T"/>, so
    /// <c>new List&lt;object&gt; { someList }</c> still adds <c>someList</c> as one item.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="collection">The collection.</param>
    /// <param name="items">The items to append.</param>
    /// <exception cref="ArgumentNullException"><paramref name="collection"/> or <paramref name="items"/> is <c>null</c>.</exception>
    public static void Add<T>(this ICollection<T> collection, IEnumerable<T> items)
    {
        Check.NotNull(collection);
        Check.NotNull(items);

        foreach (T item in items)
        {
            collection.Add(item);
        }
    }
}
