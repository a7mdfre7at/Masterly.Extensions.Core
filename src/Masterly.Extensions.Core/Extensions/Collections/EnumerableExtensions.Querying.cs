using System.Globalization;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    private const string NoElementsMessage = "Sequence contains no elements.";

    /// <summary>
    /// Pairs every item with its zero-based position, for <c>foreach</c> loops that need the index.
    /// </summary>
    /// <example><c>foreach (var (item, index) in items.WithIndex()) { Console.WriteLine($"{index}: {item}"); }</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns>Each item with its position, in order. Lazy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<(T Item, int Index)> WithIndex<T>(this IEnumerable<T> source)
    {
        Check.NotNull(source);

        return WithIndexIterator(source);
    }

    /// <summary>
    /// Checks whether the sequence has no items — the readable opposite of <c>Any()</c>.
    /// </summary>
    /// <example><c>if (errors.None()) { Save(); }</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns><c>true</c> if the sequence is empty.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static bool None<T>(this IEnumerable<T> source)
    {
        Check.NotNull(source);

        return !source.Any();
    }

    /// <summary>
    /// Checks whether no item matches <paramref name="predicate"/> — the readable opposite of <c>Any(predicate)</c>.
    /// </summary>
    /// <example><c>if (orders.None(o => o.IsOverdue)) { ... }</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="predicate">The condition.</param>
    /// <returns><c>true</c> if no item matches, including for an empty sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static bool None<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        return !source.Any(predicate);
    }

    /// <summary>
    /// Yields items up to <b>and including</b> the first one that matches <paramref name="predicate"/>, then stops.
    /// Unlike <c>TakeWhile(x => !predicate(x))</c>, the matching item itself is returned.
    /// </summary>
    /// <example><c>lines.TakeUntil(line => line.StartsWith("END"))</c> includes the END line.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="predicate">The stop condition.</param>
    /// <returns>The leading items through the first match; the whole sequence if nothing matches. Lazy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static IEnumerable<T> TakeUntil<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        return TakeUntilIterator(source, predicate);
    }

    /// <summary>
    /// Skips items up to <b>but excluding</b> the first one that matches <paramref name="predicate"/>, then yields
    /// the rest, starting with that match. Unlike <c>SkipWhile(x => !predicate(x))</c> the intent reads directly.
    /// </summary>
    /// <example><c>lines.SkipUntil(line => line.StartsWith("BEGIN"))</c> starts at the BEGIN line.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="predicate">The start condition.</param>
    /// <returns>The first match and everything after it; empty if nothing matches. Lazy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static IEnumerable<T> SkipUntil<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        return SkipUntilIterator(source, predicate);
    }

    /// <summary>
    /// Merges sequences round-robin: the first item of each, then the second of each, and so on.
    /// A sequence that runs out simply drops out; the others continue.
    /// </summary>
    /// <example><c>new[] { 1, 3, 5 }.Interleave(new[] { 2, 4 })</c> yields 1, 2, 3, 4, 5.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The first sequence.</param>
    /// <param name="others">The sequences to merge in, in turn order.</param>
    /// <returns>The merged sequence. Lazy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/>, <paramref name="others"/> or one of its sequences is <c>null</c>.</exception>
    public static IEnumerable<T> Interleave<T>(this IEnumerable<T> source, params IEnumerable<T>[] others)
    {
        Check.NotNull(source);
        Check.NotNull(others);

        foreach (IEnumerable<T> other in others)
        {
            Check.NotNull(other, nameof(others));
        }

        return InterleaveIterator(source, others);
    }

    /// <summary>
    /// Joins two sequences by key and keeps every row of both sides: outer rows that match nothing get a
    /// <c>default</c> inner, inner rows that match nothing get a <c>default</c> outer. Keys may be <c>null</c>.
    /// </summary>
    /// <example>
    /// <c>stock.FullOuterJoin(orders, s => s.Sku, o => o.Sku,
    /// (s, o, sku) => new { sku, OnHand = s?.Qty ?? 0, Ordered = o?.Qty ?? 0 })</c>
    /// </example>
    /// <typeparam name="TOuter">The outer item type.</typeparam>
    /// <typeparam name="TInner">The inner item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="outer">The outer sequence.</param>
    /// <param name="inner">The inner sequence. Buffered when enumeration starts.</param>
    /// <param name="outerKeySelector">Returns the key of an outer item.</param>
    /// <param name="innerKeySelector">Returns the key of an inner item.</param>
    /// <param name="resultSelector">Builds a result from (outer or <c>default</c>, inner or <c>default</c>, key).</param>
    /// <param name="comparer">Compares keys; default equality if <c>null</c>.</param>
    /// <returns>
    /// Outer rows in outer order (each paired with every matching inner row, in inner order), followed by the
    /// unmatched inner rows in inner order. Lazy.
    /// </returns>
    /// <exception cref="ArgumentNullException">A sequence or selector is <c>null</c>.</exception>
    public static IEnumerable<TResult> FullOuterJoin<TOuter, TInner, TKey, TResult>(
        this IEnumerable<TOuter> outer,
        IEnumerable<TInner> inner,
        Func<TOuter, TKey> outerKeySelector,
        Func<TInner, TKey> innerKeySelector,
        Func<TOuter?, TInner?, TKey, TResult> resultSelector,
        IEqualityComparer<TKey>? comparer = null)
    {
        Check.NotNull(outer);
        Check.NotNull(inner);
        Check.NotNull(outerKeySelector);
        Check.NotNull(innerKeySelector);
        Check.NotNull(resultSelector);

        return FullOuterJoinIterator(
            outer,
            inner,
            outerKeySelector,
            innerKeySelector,
            resultSelector,
            new NullSafeKeyComparer<TKey>(comparer));
    }

    /// <summary>
    /// Checks whether the items are in non-decreasing order. Empty and single-item sequences are sorted.
    /// </summary>
    /// <example><c>new[] { 1, 2, 2, 5 }.IsSorted()</c> is <c>true</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns><c>true</c> if no item is smaller than the one before it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static bool IsSorted<T>(this IEnumerable<T> source)
    {
        return source.IsSorted(null);
    }

    /// <summary>
    /// Checks whether the items are in non-decreasing order under <paramref name="comparer"/>.
    /// Empty and single-item sequences are sorted.
    /// </summary>
    /// <example><c>names.IsSorted(StringComparer.OrdinalIgnoreCase)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="comparer">Orders items; the default comparer if <c>null</c>.</param>
    /// <returns><c>true</c> if no item is smaller than the one before it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static bool IsSorted<T>(this IEnumerable<T> source, IComparer<T>? comparer)
    {
        return source.IsSortedBy(item => item, comparer);
    }

    /// <summary>
    /// Checks whether the items are in non-decreasing order of <paramref name="keySelector"/>.
    /// Empty and single-item sequences are sorted.
    /// </summary>
    /// <example><c>events.IsSortedBy(e => e.Timestamp)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="keySelector">Returns the value to order by.</param>
    /// <returns><c>true</c> if no key is smaller than the one before it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="keySelector"/> is <c>null</c>.</exception>
    public static bool IsSortedBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector)
    {
        return source.IsSortedBy(keySelector, null);
    }

    /// <summary>
    /// Checks whether the items are in non-decreasing order of <paramref name="keySelector"/> under
    /// <paramref name="comparer"/>. Empty and single-item sequences are sorted.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="keySelector">Returns the value to order by.</param>
    /// <param name="comparer">Orders keys; the default comparer if <c>null</c>.</param>
    /// <returns><c>true</c> if no key is smaller than the one before it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="keySelector"/> is <c>null</c>.</exception>
    public static bool IsSortedBy<T, TKey>(
        this IEnumerable<T> source,
        Func<T, TKey> keySelector,
        IComparer<TKey>? comparer)
    {
        Check.NotNull(source);
        Check.NotNull(keySelector);

        IComparer<TKey> keyComparer = comparer ?? Comparer<TKey>.Default;
        bool isFirst = true;

        // '!' is safe: previousKey is only compared after the first item has assigned a real key.
        TKey previousKey = default!;

        foreach (T item in source)
        {
            TKey key = keySelector(item);
            if (!isFirst && keyComparer.Compare(previousKey, key) > 0)
            {
                return false;
            }

            isFirst = false;
            previousKey = key;
        }

        return true;
    }

    /// <summary>
    /// Counts how many times each item occurs. Keys keep first-seen order.
    /// </summary>
    /// <example><c>"hello".Frequencies()</c> → <c>{ h: 1, e: 1, l: 2, o: 1 }</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns>Each distinct item with its count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static Dictionary<T, int> Frequencies<T>(this IEnumerable<T> source)
        where T : notnull
    {
        return source.Frequencies(item => item);
    }

    /// <summary>
    /// Counts how many items share each key. Keys keep first-seen order.
    /// </summary>
    /// <example><c>orders.Frequencies(o => o.Status)</c> → <c>{ Open: 12, Shipped: 40 }</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="keySelector">Returns the value to count by.</param>
    /// <param name="comparer">Compares keys; default equality if <c>null</c>.</param>
    /// <returns>Each distinct key with its count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="keySelector"/> is <c>null</c>.</exception>
    public static Dictionary<TKey, int> Frequencies<T, TKey>(
        this IEnumerable<T> source,
        Func<T, TKey> keySelector,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        Check.NotNull(source);
        Check.NotNull(keySelector);

        Dictionary<TKey, int> counts = new Dictionary<TKey, int>(comparer);
        foreach (T item in source)
        {
            TKey key = keySelector(item);
            counts[key] = counts.TryGetValue(key, out int count) ? count + 1 : 1;
        }

        return counts;
    }

    /// <summary>
    /// Flattens one level of nesting: a sequence of sequences becomes one sequence.
    /// </summary>
    /// <example><c>new[] { new[] { 1, 2 }, new[] { 3 } }.Flatten()</c> yields 1, 2, 3.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequences.</param>
    /// <returns>Every item of every inner sequence, in order. Lazy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<T> Flatten<T>(this IEnumerable<IEnumerable<T>> source)
    {
        Check.NotNull(source);

        return FlattenIterator(source);
    }

    /// <summary>
    /// Joins the items into one string with <paramref name="separator"/> between them. Values are formatted with the
    /// invariant culture, so numbers and dates look the same on every machine; <c>null</c> items become empty text.
    /// </summary>
    /// <example><c>new[] { 1.5, 2 }.JoinWith(", ")</c> → <c>"1.5, 2"</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="separator">The text to put between items.</param>
    /// <returns>The joined text. Empty for an empty sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="separator"/> is <c>null</c>.</exception>
    public static string JoinWith<T>(this IEnumerable<T> source, string separator)
    {
        Check.NotNull(source);
        Check.NotNull(separator);

        return string.Join(separator, source.Select(item => Convert.ToString(item, CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Joins the items into one string with <paramref name="separator"/> between them. Values are formatted with the
    /// invariant culture; <c>null</c> items become empty text.
    /// </summary>
    /// <example><c>ids.JoinWith(',')</c> → <c>"3,7,12"</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="separator">The character to put between items.</param>
    /// <returns>The joined text. Empty for an empty sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static string JoinWith<T>(this IEnumerable<T> source, char separator)
    {
        return source.JoinWith(separator.ToString());
    }

    /// <summary>
    /// Finds the smallest and the largest item in a single pass.
    /// </summary>
    /// <example><c>var (low, high) = prices.MinMax();</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns>The minimum and the maximum.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> is empty.</exception>
    public static (T Min, T Max) MinMax<T>(this IEnumerable<T> source)
    {
        return source.MinMax(null);
    }

    /// <summary>
    /// Finds the smallest and the largest item under <paramref name="comparer"/> in a single pass.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="comparer">Orders items; the default comparer if <c>null</c>.</param>
    /// <returns>The minimum and the maximum.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> is empty.</exception>
    public static (T Min, T Max) MinMax<T>(this IEnumerable<T> source, IComparer<T>? comparer)
    {
        Check.NotNull(source);

        IComparer<T> itemComparer = comparer ?? Comparer<T>.Default;
        using IEnumerator<T> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            throw new InvalidOperationException(NoElementsMessage);
        }

        T min = enumerator.Current;
        T max = enumerator.Current;
        while (enumerator.MoveNext())
        {
            T item = enumerator.Current;
            if (itemComparer.Compare(item, min) < 0)
            {
                min = item;
            }
            else if (itemComparer.Compare(item, max) > 0)
            {
                max = item;
            }
        }

        return (min, max);
    }

    /// <summary>
    /// Returns the items in a random order (Fisher–Yates on a copy; the source is not changed).
    /// The same seed gives the same order, which keeps tests deterministic.
    /// </summary>
    /// <example><c>questions.InRandomOrder(new Random(seed)).Take(10)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="random">The random source.</param>
    /// <returns>A shuffled copy of the items. The copy is made when enumeration starts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="random"/> is <c>null</c>.</exception>
    public static IEnumerable<T> InRandomOrder<T>(this IEnumerable<T> source, Random random)
    {
        Check.NotNull(source);
        Check.NotNull(random);

        return InRandomOrderIterator(source, random);
    }

    private static IEnumerable<(T Item, int Index)> WithIndexIterator<T>(IEnumerable<T> source)
    {
        int index = 0;
        foreach (T item in source)
        {
            yield return (item, index++);
        }
    }

    private static IEnumerable<T> TakeUntilIterator<T>(IEnumerable<T> source, Func<T, bool> predicate)
    {
        foreach (T item in source)
        {
            yield return item;

            if (predicate(item))
            {
                yield break;
            }
        }
    }

    private static IEnumerable<T> SkipUntilIterator<T>(IEnumerable<T> source, Func<T, bool> predicate)
    {
        bool started = false;
        foreach (T item in source)
        {
            if (!started && !predicate(item))
            {
                continue;
            }

            started = true;
            yield return item;
        }
    }

    private static IEnumerable<T> InterleaveIterator<T>(IEnumerable<T> source, IEnumerable<T>[] others)
    {
        List<IEnumerator<T>> enumerators = new List<IEnumerator<T>>(others.Length + 1);
        try
        {
            enumerators.Add(source.GetEnumerator());
            foreach (IEnumerable<T> other in others)
            {
                enumerators.Add(other.GetEnumerator());
            }

            while (enumerators.Count > 0)
            {
                for (int i = 0; i < enumerators.Count; i++)
                {
                    if (enumerators[i].MoveNext())
                    {
                        yield return enumerators[i].Current;
                        continue;
                    }

                    enumerators[i].Dispose();
                    enumerators.RemoveAt(i--);
                }
            }
        }
        finally
        {
            foreach (IEnumerator<T> enumerator in enumerators)
            {
                enumerator.Dispose();
            }
        }
    }

    private static IEnumerable<TResult> FullOuterJoinIterator<TOuter, TInner, TKey, TResult>(
        IEnumerable<TOuter> outer,
        IEnumerable<TInner> inner,
        Func<TOuter, TKey> outerKeySelector,
        Func<TInner, TKey> innerKeySelector,
        Func<TOuter?, TInner?, TKey, TResult> resultSelector,
        NullSafeKeyComparer<TKey> comparer)
    {
        List<TInner> innerItems = inner.ToList();
        List<TKey> innerKeys = innerItems.Select(innerKeySelector).ToList();
        bool[] matched = new bool[innerItems.Count];

        Dictionary<NullSafeKey<TKey>, List<int>> innerIndexesByKey =
            new Dictionary<NullSafeKey<TKey>, List<int>>(comparer);
        for (int i = 0; i < innerItems.Count; i++)
        {
            innerIndexesByKey.GetOrAdd(new NullSafeKey<TKey>(innerKeys[i]), _ => new List<int>()).Add(i);
        }

        foreach (TOuter outerItem in outer)
        {
            TKey key = outerKeySelector(outerItem);
            if (!innerIndexesByKey.TryGetValue(new NullSafeKey<TKey>(key), out List<int>? innerIndexes))
            {
                yield return resultSelector(outerItem, default, key);
                continue;
            }

            foreach (int innerIndex in innerIndexes)
            {
                matched[innerIndex] = true;
                yield return resultSelector(outerItem, innerItems[innerIndex], key);
            }
        }

        for (int i = 0; i < innerItems.Count; i++)
        {
            if (!matched[i])
            {
                yield return resultSelector(default, innerItems[i], innerKeys[i]);
            }
        }
    }

    private static IEnumerable<T> FlattenIterator<T>(IEnumerable<IEnumerable<T>> source)
    {
        foreach (IEnumerable<T> inner in source)
        {
            if (inner is null)
            {
                continue;
            }

            foreach (T item in inner)
            {
                yield return item;
            }
        }
    }

    private static IEnumerable<T> InRandomOrderIterator<T>(IEnumerable<T> source, Random random)
    {
        T[] items = source.ToArray();
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }

        foreach (T item in items)
        {
            yield return item;
        }
    }
}
