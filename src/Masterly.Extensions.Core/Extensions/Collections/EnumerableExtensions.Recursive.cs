using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <remarks>
/// RecursiveJoin builds a tree from a flat list. In its parameters, <c>parentKeySelector</c> returns an
/// item's own key (the key its children point to) and <c>childKeySelector</c> returns the key of the item's
/// parent. An item is a root when its parent key matches no item; a <c>null</c> parent key is fine.
/// Result selectors receive the item, its index among its siblings, its depth (roots are 0) and its children.
/// </remarks>
public static partial class EnumerableExtenstions
{
    /// <summary>
    /// Builds a tree from a flat list of items that point to their parent.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The tree node type.</typeparam>
    /// <param name="source">The flat items.</param>
    /// <param name="parentKeySelector">Returns an item's own key.</param>
    /// <param name="childKeySelector">Returns the key of an item's parent.</param>
    /// <param name="resultSelector">Creates a node from (item, children).</param>
    /// <returns>The root nodes.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveJoin<TSource, TKey, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, TKey> parentKeySelector,
        Func<TSource, TKey> childKeySelector,
        Func<TSource, IEnumerable<TResult>, TResult> resultSelector)
    {
        return source.RecursiveJoin(parentKeySelector, childKeySelector, resultSelector, Comparer<TKey>.Default);
    }

    /// <summary>
    /// Builds a tree from a flat list of items that point to their parent.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The tree node type.</typeparam>
    /// <param name="source">The flat items.</param>
    /// <param name="parentKeySelector">Returns an item's own key.</param>
    /// <param name="childKeySelector">Returns the key of an item's parent.</param>
    /// <param name="resultSelector">Creates a node from (item, index among siblings, children).</param>
    /// <returns>The root nodes.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveJoin<TSource, TKey, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, TKey> parentKeySelector,
        Func<TSource, TKey> childKeySelector,
        Func<TSource, int, IEnumerable<TResult>, TResult> resultSelector)
    {
        return source.RecursiveJoin(parentKeySelector, childKeySelector, resultSelector, Comparer<TKey>.Default);
    }

    /// <summary>
    /// Builds a tree from a flat list of items that point to their parent.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The tree node type.</typeparam>
    /// <param name="source">The flat items.</param>
    /// <param name="parentKeySelector">Returns an item's own key.</param>
    /// <param name="childKeySelector">Returns the key of an item's parent.</param>
    /// <param name="resultSelector">Creates a node from (item, children).</param>
    /// <param name="comparer">Compares keys, or <c>null</c> for the default.</param>
    /// <returns>The root nodes.</returns>
    /// <exception cref="ArgumentNullException">A selector or <paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveJoin<TSource, TKey, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, TKey> parentKeySelector,
        Func<TSource, TKey> childKeySelector,
        Func<TSource, IEnumerable<TResult>, TResult> resultSelector,
        IComparer<TKey>? comparer)
    {
        Check.NotNull(resultSelector);

        return source.RecursiveJoin(
            parentKeySelector,
            childKeySelector,
            (TSource element, int index, int depth, IEnumerable<TResult> children) =>
                resultSelector(element, children),
            comparer);
    }

    /// <summary>
    /// Builds a tree from a flat list of items that point to their parent.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The tree node type.</typeparam>
    /// <param name="source">The flat items.</param>
    /// <param name="parentKeySelector">Returns an item's own key.</param>
    /// <param name="childKeySelector">Returns the key of an item's parent.</param>
    /// <param name="resultSelector">Creates a node from (item, index among siblings, children).</param>
    /// <param name="comparer">Compares keys, or <c>null</c> for the default.</param>
    /// <returns>The root nodes.</returns>
    /// <exception cref="ArgumentNullException">A selector or <paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveJoin<TSource, TKey, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, TKey> parentKeySelector,
        Func<TSource, TKey> childKeySelector,
        Func<TSource, int, IEnumerable<TResult>, TResult> resultSelector,
        IComparer<TKey>? comparer)
    {
        Check.NotNull(resultSelector);

        return source.RecursiveJoin(
            parentKeySelector,
            childKeySelector,
            (TSource element, int index, int depth, IEnumerable<TResult> children) =>
                resultSelector(element, index, children),
            comparer);
    }

    /// <summary>
    /// Builds a tree from a flat list of items that point to their parent.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The tree node type.</typeparam>
    /// <param name="source">The flat items.</param>
    /// <param name="parentKeySelector">Returns an item's own key.</param>
    /// <param name="childKeySelector">Returns the key of an item's parent.</param>
    /// <param name="resultSelector">Creates a node from (item, index among siblings, depth, children).</param>
    /// <returns>The root nodes.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveJoin<TSource, TKey, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, TKey> parentKeySelector,
        Func<TSource, TKey> childKeySelector,
        Func<TSource, int, int, IEnumerable<TResult>, TResult> resultSelector)
    {
        return source.RecursiveJoin(parentKeySelector, childKeySelector, resultSelector, Comparer<TKey>.Default);
    }

    /// <summary>
    /// Builds a tree from a flat list of items that point to their parent.
    /// Runs in O(n log n), reads <paramref name="source"/> once, and accepts <c>null</c> keys.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The tree node type.</typeparam>
    /// <param name="source">The flat items.</param>
    /// <param name="parentKeySelector">Returns an item's own key.</param>
    /// <param name="childKeySelector">Returns the key of an item's parent.</param>
    /// <param name="resultSelector">Creates a node from (item, index among siblings, depth, children).</param>
    /// <param name="comparer">Compares keys, or <c>null</c> for the default.</param>
    /// <returns>The root nodes.</returns>
    /// <exception cref="ArgumentNullException">A selector or <paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveJoin<TSource, TKey, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, TKey> parentKeySelector,
        Func<TSource, TKey> childKeySelector,
        Func<TSource, int, int, IEnumerable<TResult>, TResult> resultSelector,
        IComparer<TKey>? comparer)
    {
        Check.NotNull(source);
        Check.NotNull(parentKeySelector);
        Check.NotNull(childKeySelector);
        Check.NotNull(resultSelector);

        List<TSource> items = source.ToList();
        NullSafeKeyComparer<TKey> keyComparer = new NullSafeKeyComparer<TKey>(comparer);
        SortedSet<NullSafeKey<TKey>> ownKeys = new SortedSet<NullSafeKey<TKey>>(keyComparer);
        SortedDictionary<NullSafeKey<TKey>, List<TSource>> childrenByParentKey =
            new SortedDictionary<NullSafeKey<TKey>, List<TSource>>(keyComparer);

        foreach (TSource item in items)
        {
            ownKeys.Add(new NullSafeKey<TKey>(parentKeySelector(item)));

            NullSafeKey<TKey> parentKey = new NullSafeKey<TKey>(childKeySelector(item));
            if (!childrenByParentKey.TryGetValue(parentKey, out List<TSource>? siblings))
            {
                siblings = new List<TSource>();
                childrenByParentKey[parentKey] = siblings;
            }

            siblings.Add(item);
        }

        IEnumerable<TResult> SelectChildren(TSource parent, int depth)
        {
            NullSafeKey<TKey> ownKey = new NullSafeKey<TKey>(parentKeySelector(parent));
            if (!childrenByParentKey.TryGetValue(ownKey, out List<TSource>? children))
            {
                return Enumerable.Empty<TResult>();
            }

            return children.Select((child, index) =>
                resultSelector(child, index, depth, SelectChildren(child, depth + 1)));
        }

        return items
            .Where(item => !ownKeys.Contains(new NullSafeKey<TKey>(childKeySelector(item))))
            .Select((root, index) => resultSelector(root, index, 0, SelectChildren(root, 1)));
    }

    /// <summary>
    /// Flattens a tree depth-first: each item is followed by its descendants.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The top-level items.</param>
    /// <param name="childSelector">Returns an item's children (<c>null</c> means none).</param>
    /// <returns>All items in the tree.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TSource> RecursiveSelect<TSource>(
        this IEnumerable<TSource> source,
        Func<TSource, IEnumerable<TSource>?> childSelector)
    {
        return source.RecursiveSelect(childSelector, element => element);
    }

    /// <summary>
    /// Flattens a tree depth-first and projects each item.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TResult">The projected type.</typeparam>
    /// <param name="source">The top-level items.</param>
    /// <param name="childSelector">Returns an item's children (<c>null</c> means none).</param>
    /// <param name="selector">Projects (item).</param>
    /// <returns>The projected items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveSelect<TSource, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, IEnumerable<TSource>?> childSelector,
        Func<TSource, TResult> selector)
    {
        Check.NotNull(selector);

        return source.RecursiveSelect(childSelector, (element, index, depth) => selector(element));
    }

    /// <summary>
    /// Flattens a tree depth-first and projects each item.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TResult">The projected type.</typeparam>
    /// <param name="source">The top-level items.</param>
    /// <param name="childSelector">Returns an item's children (<c>null</c> means none).</param>
    /// <param name="selector">Projects (item, index among siblings).</param>
    /// <returns>The projected items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveSelect<TSource, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, IEnumerable<TSource>?> childSelector,
        Func<TSource, int, TResult> selector)
    {
        Check.NotNull(selector);

        return source.RecursiveSelect(childSelector, (element, index, depth) => selector(element, index));
    }

    /// <summary>
    /// Flattens a tree depth-first and projects each item.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TResult">The projected type.</typeparam>
    /// <param name="source">The top-level items.</param>
    /// <param name="childSelector">Returns an item's children (<c>null</c> means none).</param>
    /// <param name="selector">Projects (item, index among siblings, depth).</param>
    /// <returns>The projected items.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TResult> RecursiveSelect<TSource, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, IEnumerable<TSource>?> childSelector,
        Func<TSource, int, int, TResult> selector)
    {
        Check.NotNull(source);
        Check.NotNull(childSelector);
        Check.NotNull(selector);

        return RecursiveSelectCore(source, childSelector, selector, 0);
    }

    private static IEnumerable<TResult> RecursiveSelectCore<TSource, TResult>(
        IEnumerable<TSource> source,
        Func<TSource, IEnumerable<TSource>?> childSelector,
        Func<TSource, int, int, TResult> selector,
        int depth)
    {
        return source.SelectMany((element, index) => new[] { selector(element, index, depth) }
            .Concat(RecursiveSelectCore(
                childSelector(element) ?? Enumerable.Empty<TSource>(),
                childSelector,
                selector,
                depth + 1)));
    }
}
