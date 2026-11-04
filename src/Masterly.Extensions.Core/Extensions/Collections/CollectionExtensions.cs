using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <summary>
/// Extension methods for <see cref="ICollection{T}"/>.
/// </summary>
public static class CollectionExtensions
{
    /// <summary>
    /// Checks whether the collection is <c>null</c> or has no items.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The collection.</param>
    /// <returns><c>true</c> if the collection is <c>null</c> or empty.</returns>
    public static bool IsNullOrEmpty<T>([NotNullWhen(false)] this ICollection<T>? source)
    {
        return source is null || source.Count == 0;
    }

    /// <summary>
    /// Adds the item if the collection does not already contain it.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The collection.</param>
    /// <param name="item">The item to add.</param>
    /// <returns><c>true</c> if the item was added.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static bool AddIfNotContains<T>(this ICollection<T> source, T item)
    {
        Check.NotNull(source);

        if (source.Contains(item))
        {
            return false;
        }

        source.Add(item);
        return true;
    }

    /// <summary>
    /// Adds each item the collection does not already contain.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The collection.</param>
    /// <param name="items">The items to add.</param>
    /// <returns>The items that were added.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="items"/> is <c>null</c>.</exception>
    public static IEnumerable<T> AddIfNotContains<T>(this ICollection<T> source, IEnumerable<T> items)
    {
        Check.NotNull(source);
        Check.NotNull(items);

        List<T> addedItems = new List<T>();
        foreach (T item in items)
        {
            if (source.AddIfNotContains(item))
            {
                addedItems.Add(item);
            }
        }

        return addedItems;
    }

    /// <summary>
    /// Adds an item created by <paramref name="itemFactory"/> if no item matches <paramref name="predicate"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The collection.</param>
    /// <param name="predicate">Decides whether a matching item already exists.</param>
    /// <param name="itemFactory">Creates the item. Called only when it is added.</param>
    /// <returns><c>true</c> if an item was added.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static bool AddIfNotContains<T>(this ICollection<T> source, Func<T, bool> predicate, Func<T> itemFactory)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);
        Check.NotNull(itemFactory);

        if (source.Any(predicate))
        {
            return false;
        }

        source.Add(itemFactory());
        return true;
    }

    /// <summary>
    /// Removes every item that matches <paramref name="predicate"/>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The collection.</param>
    /// <param name="predicate">Selects the items to remove.</param>
    /// <returns>The removed items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static IList<T> RemoveAll<T>(this ICollection<T> source, Func<T, bool> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        List<T> itemsToRemove = source.Where(predicate).ToList();
        foreach (T item in itemsToRemove)
        {
            source.Remove(item);
        }

        return itemsToRemove;
    }

    /// <summary>
    /// Removes each of the given items from the collection.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The collection.</param>
    /// <param name="items">The items to remove.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="items"/> is <c>null</c>.</exception>
    public static void RemoveAll<T>(this ICollection<T> source, IEnumerable<T> items)
    {
        Check.NotNull(source);
        Check.NotNull(items);

        foreach (T item in items.ToList())
        {
            source.Remove(item);
        }
    }
}
