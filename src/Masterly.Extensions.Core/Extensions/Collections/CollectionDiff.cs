using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <summary>
/// The result of <see cref="EnumerableExtenstions.DiffWith{T, TKey}"/>: how a collection changed between two versions.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class CollectionDiff<T>
{
    private CollectionDiff(
        IReadOnlyList<T> added,
        IReadOnlyList<T> removed,
        IReadOnlyList<(T Old, T New)> changed,
        IReadOnlyList<(T Old, T New)> unchanged)
    {
        Added = added;
        Removed = removed;
        Changed = changed;
        Unchanged = unchanged;
    }

    /// <summary>
    /// Gets the items whose key exists only in the new version, in new-version order.
    /// </summary>
    public IReadOnlyList<T> Added { get; }

    /// <summary>
    /// Gets the items whose key exists only in the old version, in old-version order.
    /// </summary>
    public IReadOnlyList<T> Removed { get; }

    /// <summary>
    /// Gets the items present in both versions whose values differ, as (old, new) pairs.
    /// </summary>
    public IReadOnlyList<(T Old, T New)> Changed { get; }

    /// <summary>
    /// Gets the items present in both versions with equal values, as (old, new) pairs.
    /// </summary>
    public IReadOnlyList<(T Old, T New)> Unchanged { get; }

    /// <summary>
    /// Gets a value indicating whether anything was added, removed or changed.
    /// </summary>
    public bool HasChanges => Added.Count > 0 || Removed.Count > 0 || Changed.Count > 0;

    internal static CollectionDiff<T> Create<TKey>(
        IEnumerable<T> oldItems,
        IEnumerable<T> newItems,
        Func<T, TKey> keySelector,
        IEqualityComparer<T> valueComparer,
        IEqualityComparer<TKey> keyComparer)
    {
        Dictionary<NullSafeKey<TKey>, T> oldByKey = IndexByKey(oldItems, keySelector, keyComparer, nameof(oldItems));
        Dictionary<NullSafeKey<TKey>, T> newByKey = IndexByKey(newItems, keySelector, keyComparer, nameof(newItems));

        List<T> added = new List<T>();
        List<(T Old, T New)> changed = new List<(T Old, T New)>();
        List<(T Old, T New)> unchanged = new List<(T Old, T New)>();

        foreach (KeyValuePair<NullSafeKey<TKey>, T> entry in newByKey)
        {
            if (!oldByKey.TryGetValue(entry.Key, out T? oldItem))
            {
                added.Add(entry.Value);
                continue;
            }

            List<(T Old, T New)> target = valueComparer.Equals(oldItem, entry.Value) ? unchanged : changed;
            target.Add((oldItem, entry.Value));
        }

        List<T> removed = new List<T>();
        foreach (KeyValuePair<NullSafeKey<TKey>, T> entry in oldByKey)
        {
            if (!newByKey.ContainsKey(entry.Key))
            {
                removed.Add(entry.Value);
            }
        }

        return new CollectionDiff<T>(added, removed, changed, unchanged);
    }

    private static Dictionary<NullSafeKey<TKey>, T> IndexByKey<TKey>(
        IEnumerable<T> items,
        Func<T, TKey> keySelector,
        IEqualityComparer<TKey> keyComparer,
        string parameterName)
    {
        // Dictionary keeps insertion order as long as nothing is removed, which preserves the input order.
        Dictionary<NullSafeKey<TKey>, T> index =
            new Dictionary<NullSafeKey<TKey>, T>(new NullSafeKeyComparer<TKey>(keyComparer));

        foreach (T item in items)
        {
            TKey key = keySelector(item);
            if (index.ContainsKey(new NullSafeKey<TKey>(key)))
            {
                throw new ArgumentException($"The key '{key}' appears more than once.", parameterName);
            }

            index.Add(new NullSafeKey<TKey>(key), item);
        }

        return index;
    }
}
