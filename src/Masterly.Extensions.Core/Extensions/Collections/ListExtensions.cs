using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <summary>
/// Extension methods for <see cref="IList{T}"/>.
/// </summary>
public static class ListExtensions
{
    /// <summary>
    /// Inserts items into the list starting at <paramref name="index"/>, keeping their order.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="index">Where to insert, from 0 to the list's count (count appends).</param>
    /// <param name="items">The items to insert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="items"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is negative or greater than the count.</exception>
    public static void InsertRange<TSource>(this IList<TSource> source, int index, IEnumerable<TSource> items)
    {
        Check.NotNull(source);
        Check.NotNull(items);
        Check.InRange(index, 0, source.Count);

        foreach (TSource item in items)
        {
            source.Insert(index++, item);
        }
    }

    /// <summary>
    /// Finds the index of the first item that matches <paramref name="selector"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">The condition.</param>
    /// <returns>The index, or -1 if no item matches.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    public static int FindIndex<T>(this IList<T> source, Predicate<T> selector)
    {
        Check.NotNull(source);
        Check.NotNull(selector);

        for (int i = 0; i < source.Count; ++i)
        {
            if (selector(source[i]))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Inserts the item at the start of the list.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="item">The item.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static void AddFirst<T>(this IList<T> source, T item)
    {
        Check.NotNull(source);

        source.Insert(0, item);
    }

    /// <summary>
    /// Adds the item at the end of the list.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="item">The item.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static void AddLast<T>(this IList<T> source, T item)
    {
        Check.NotNull(source);

        source.Insert(source.Count, item);
    }

    /// <summary>
    /// Inserts <paramref name="item"/> right after <paramref name="existingItem"/>.
    /// If <paramref name="existingItem"/> is not in the list, the item is inserted at the start.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="existingItem">The item to insert after.</param>
    /// <param name="item">The item to insert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static void InsertAfter<T>(this IList<T> source, T existingItem, T item)
    {
        Check.NotNull(source);

        InsertAfterIndex(source, source.IndexOf(existingItem), item);
    }

    /// <summary>
    /// Inserts <paramref name="item"/> right after the first item matching <paramref name="selector"/>.
    /// If nothing matches, the item is inserted at the start.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Finds the item to insert after.</param>
    /// <param name="item">The item to insert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    public static void InsertAfter<T>(this IList<T> source, Predicate<T> selector, T item)
    {
        Check.NotNull(source);
        Check.NotNull(selector);

        InsertAfterIndex(source, source.FindIndex(selector), item);
    }

    /// <summary>
    /// Inserts <paramref name="item"/> right before <paramref name="existingItem"/>.
    /// If <paramref name="existingItem"/> is not in the list, the item is added at the end.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="existingItem">The item to insert before.</param>
    /// <param name="item">The item to insert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static void InsertBefore<T>(this IList<T> source, T existingItem, T item)
    {
        Check.NotNull(source);

        InsertBeforeIndex(source, source.IndexOf(existingItem), item);
    }

    /// <summary>
    /// Inserts <paramref name="item"/> right before the first item matching <paramref name="selector"/>.
    /// If nothing matches, the item is added at the end.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Finds the item to insert before.</param>
    /// <param name="item">The item to insert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    public static void InsertBefore<T>(this IList<T> source, Predicate<T> selector, T item)
    {
        Check.NotNull(source);
        Check.NotNull(selector);

        InsertBeforeIndex(source, source.FindIndex(selector), item);
    }

    /// <summary>
    /// Replaces every item that matches <paramref name="selector"/> with <paramref name="item"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Selects the items to replace.</param>
    /// <param name="item">The replacement.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    public static void ReplaceWhile<T>(this IList<T> source, Predicate<T> selector, T item)
    {
        Check.NotNull(source);

        source.ReplaceWhile(selector, _ => item);
    }

    /// <summary>
    /// Replaces every item that matches <paramref name="selector"/> with the result of <paramref name="itemFactory"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Selects the items to replace.</param>
    /// <param name="itemFactory">Creates the replacement from the current item.</param>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static void ReplaceWhile<T>(this IList<T> source, Predicate<T> selector, Func<T, T> itemFactory)
    {
        Check.NotNull(source);
        Check.NotNull(selector);
        Check.NotNull(itemFactory);

        for (int i = 0; i < source.Count; i++)
        {
            if (selector(source[i]))
            {
                source[i] = itemFactory(source[i]);
            }
        }
    }

    /// <summary>
    /// Replaces the first item that matches <paramref name="selector"/> with <paramref name="item"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Finds the item to replace.</param>
    /// <param name="item">The replacement.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    public static void ReplaceOne<T>(this IList<T> source, Predicate<T> selector, T item)
    {
        Check.NotNull(source);

        source.ReplaceOne(selector, _ => item);
    }

    /// <summary>
    /// Replaces the first item that matches <paramref name="selector"/> with the result of <paramref name="itemFactory"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Finds the item to replace.</param>
    /// <param name="itemFactory">Creates the replacement from the current item.</param>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static void ReplaceOne<T>(this IList<T> source, Predicate<T> selector, Func<T, T> itemFactory)
    {
        Check.NotNull(source);
        Check.NotNull(selector);
        Check.NotNull(itemFactory);

        int index = source.FindIndex(selector);
        if (index >= 0)
        {
            source[index] = itemFactory(source[index]);
        }
    }

    /// <summary>
    /// Replaces the first occurrence of <paramref name="item"/> (by equality) with <paramref name="replaceWith"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="item">The item to replace.</param>
    /// <param name="replaceWith">The replacement.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static void ReplaceOne<T>(this IList<T> source, T item, T replaceWith)
    {
        Check.NotNull(source);

        int index = source.IndexOf(item);
        if (index >= 0)
        {
            source[index] = replaceWith;
        }
    }

    /// <summary>
    /// Moves the first item that matches <paramref name="selector"/> to <paramref name="targetIndex"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Finds the item to move.</param>
    /// <param name="targetIndex">The index the item should end up at.</param>
    /// <returns><c>true</c> if an item was found (and moved, if needed); <c>false</c> if nothing matched.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="targetIndex"/> is outside the list (always the case for an empty list).
    /// </exception>
    public static bool MoveItem<T>(this IList<T> source, Predicate<T> selector, int targetIndex)
    {
        Check.NotNull(source);
        Check.NotNull(selector);
        Check.InRange(targetIndex, 0, source.Count - 1);

        int currentIndex = source.FindIndex(selector);
        if (currentIndex < 0)
        {
            return false;
        }

        if (currentIndex != targetIndex)
        {
            T item = source[currentIndex];
            source.RemoveAt(currentIndex);
            source.Insert(targetIndex, item);
        }

        return true;
    }

    /// <summary>
    /// Returns the first item matching <paramref name="selector"/>, or adds and returns a new one.
    /// Works for value types too (a match of <c>0</c> or <c>default</c> counts as found).
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="selector">Finds an existing item.</param>
    /// <param name="factory">Creates the item when none matches.</param>
    /// <returns>The existing or newly added item.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static T GetOrAdd<T>(this IList<T> source, Func<T, bool> selector, Func<T> factory)
    {
        Check.NotNull(source);
        Check.NotNull(selector);
        Check.NotNull(factory);

        int index = source.FindIndex(item => selector(item));
        if (index >= 0)
        {
            return source[index];
        }

        T newItem = factory();
        source.Add(newItem);
        return newItem;
    }

    /// <summary>
    /// Deconstructs the first two items: <c>var (name, domain) = email.Split('@');</c>.
    /// Works on arrays and any <see cref="IList{T}"/>. Extra items are ignored.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The list has fewer than two items.</exception>
    public static void Deconstruct<T>(this IList<T> source, out T first, out T second)
    {
        RequireCount(source, 2);

        first = source[0];
        second = source[1];
    }

    /// <summary>
    /// Deconstructs the first three items: <c>var (year, month, day) = "2024-05-17".Split('-');</c>.
    /// Extra items are ignored.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <param name="third">The third item.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The list has fewer than three items.</exception>
    public static void Deconstruct<T>(this IList<T> source, out T first, out T second, out T third)
    {
        RequireCount(source, 3);

        (first, second) = (source[0], source[1]);
        third = source[2];
    }

    /// <summary>
    /// Deconstructs the first four items. Extra items are ignored.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <param name="third">The third item.</param>
    /// <param name="fourth">The fourth item.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The list has fewer than four items.</exception>
    public static void Deconstruct<T>(this IList<T> source, out T first, out T second, out T third, out T fourth)
    {
        RequireCount(source, 4);

        (first, second) = (source[0], source[1]);
        (third, fourth) = (source[2], source[3]);
    }

    /// <summary>
    /// Deconstructs the first five items. Extra items are ignored.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The list.</param>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <param name="third">The third item.</param>
    /// <param name="fourth">The fourth item.</param>
    /// <param name="fifth">The fifth item.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The list has fewer than five items.</exception>
    public static void Deconstruct<T>(
        this IList<T> source,
        out T first,
        out T second,
        out T third,
        out T fourth,
        out T fifth)
    {
        RequireCount(source, 5);

        (first, second) = (source[0], source[1]);
        (third, fourth, fifth) = (source[2], source[3], source[4]);
    }

    private static void RequireCount<T>(IList<T> source, int requiredCount)
    {
        Check.NotNull(source);

        if (source.Count < requiredCount)
        {
            throw new ArgumentException(
                $"Cannot deconstruct a list of {source.Count} items into {requiredCount} variables.",
                nameof(source));
        }
    }

    private static void InsertAfterIndex<T>(IList<T> source, int index, T item)
    {
        if (index < 0)
        {
            source.Insert(0, item);
            return;
        }

        source.Insert(index + 1, item);
    }

    private static void InsertBeforeIndex<T>(IList<T> source, int index, T item)
    {
        if (index < 0)
        {
            source.Add(item);
            return;
        }

        source.Insert(index, item);
    }
}
