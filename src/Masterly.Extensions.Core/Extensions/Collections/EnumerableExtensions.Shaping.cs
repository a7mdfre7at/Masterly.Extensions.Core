using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtenstions
{
    /// <summary>
    /// Filters the sequence only when <paramref name="condition"/> is <c>true</c>.
    /// Removes the <c>if (x) query = query.Where(...)</c> boilerplate from optional filters.
    /// </summary>
    /// <example><c>users.WhereIf(onlyActive, u => u.IsActive)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="condition">Whether to apply the filter.</param>
    /// <param name="predicate">The filter.</param>
    /// <returns>The filtered sequence, or the original one when the condition is <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static IEnumerable<T> WhereIf<T>(this IEnumerable<T> source, bool condition, Func<T, bool> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        return condition ? source.Where(predicate) : source;
    }

    /// <summary>
    /// Splits the sequence in one pass into the items that match and the items that do not.
    /// </summary>
    /// <example><c>var (adults, minors) = people.Partition(p => p.Age >= 18);</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="predicate">The condition.</param>
    /// <returns>The matching and the non-matching items, each in their original order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static (IReadOnlyList<T> Matched, IReadOnlyList<T> Unmatched) Partition<T>(
        this IEnumerable<T> source,
        Func<T, bool> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        List<T> matched = new List<T>();
        List<T> unmatched = new List<T>();

        foreach (T item in source)
        {
            (predicate(item) ? matched : unmatched).Add(item);
        }

        return (matched, unmatched);
    }

    /// <summary>
    /// Returns each item paired with the one before it: [a, b, c] → (a, b), (b, c).
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns>The consecutive pairs. Empty when the sequence has fewer than two items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<(T Previous, T Current)> Pairwise<T>(this IEnumerable<T> source)
    {
        return source.Pairwise((previous, current) => (previous, current));
    }

    /// <summary>
    /// Combines each item with the one before it, for example to compute differences between readings.
    /// </summary>
    /// <example><c>readings.Pairwise((before, after) => after - before)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="resultSelector">Combines (previous, current).</param>
    /// <returns>One result per consecutive pair.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="resultSelector"/> is <c>null</c>.</exception>
    public static IEnumerable<TResult> Pairwise<T, TResult>(
        this IEnumerable<T> source,
        Func<T, T, TResult> resultSelector)
    {
        Check.NotNull(source);
        Check.NotNull(resultSelector);

        return PairwiseIterator(source, resultSelector);
    }

    /// <summary>
    /// Compares an old and a new version of a collection by key and reports what was added, removed,
    /// changed and left unchanged. Useful for syncing a database, a UI list or a cache.
    /// </summary>
    /// <example>
    /// <code>
    /// CollectionDiff&lt;Product&gt; diff = savedProducts.DiffWith(incomingProducts, p => p.Id);
    /// foreach ((Product old, Product updated) in diff.Changed) { ... }
    /// </code>
    /// </example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TKey">The key that identifies the same item in both versions.</typeparam>
    /// <param name="oldItems">The previous version.</param>
    /// <param name="newItems">The current version.</param>
    /// <param name="keySelector">Returns an item's identity.</param>
    /// <param name="valueComparer">Decides whether two items with the same key differ; default equality if <c>null</c>.</param>
    /// <param name="keyComparer">Compares keys; default equality if <c>null</c>.</param>
    /// <returns>The differences.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="oldItems"/>, <paramref name="newItems"/> or <paramref name="keySelector"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">A key appears twice in the same version.</exception>
    public static CollectionDiff<T> DiffWith<T, TKey>(
        this IEnumerable<T> oldItems,
        IEnumerable<T> newItems,
        Func<T, TKey> keySelector,
        IEqualityComparer<T>? valueComparer = null,
        IEqualityComparer<TKey>? keyComparer = null)
    {
        Check.NotNull(oldItems);
        Check.NotNull(newItems);
        Check.NotNull(keySelector);

        return CollectionDiff<T>.Create(
            oldItems,
            newItems,
            keySelector,
            valueComparer ?? EqualityComparer<T>.Default,
            keyComparer ?? EqualityComparer<TKey>.Default);
    }

    /// <summary>
    /// Orders items so that every item comes after the items it depends on.
    /// Dependencies that are not in <paramref name="source"/> are included too.
    /// </summary>
    /// <example><c>projects.TopologicalSort(p => p.References)</c> returns a valid build order.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items to order.</param>
    /// <param name="dependenciesSelector">Returns what an item depends on (<c>null</c> means nothing).</param>
    /// <param name="comparer">Identifies equal items; default equality if <c>null</c>.</param>
    /// <returns>The items, dependencies first. Ties keep the input order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="dependenciesSelector"/> is <c>null</c>.</exception>
    /// <exception cref="CyclicDependencyException">The dependencies contain a cycle. The exception lists it.</exception>
    public static IReadOnlyList<T> TopologicalSort<T>(
        this IEnumerable<T> source,
        Func<T, IEnumerable<T>?> dependenciesSelector,
        IEqualityComparer<T>? comparer = null)
        where T : notnull
    {
        Check.NotNull(source);
        Check.NotNull(dependenciesSelector);

        return new TopologicalSorter<T>(dependenciesSelector, comparer).Sort(source);
    }

    private static IEnumerable<TResult> PairwiseIterator<T, TResult>(
        IEnumerable<T> source,
        Func<T, T, TResult> resultSelector)
    {
        using IEnumerator<T> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            yield break;
        }

        T previous = enumerator.Current;
        while (enumerator.MoveNext())
        {
            T current = enumerator.Current;
            yield return resultSelector(previous, current);
            previous = current;
        }
    }
}
