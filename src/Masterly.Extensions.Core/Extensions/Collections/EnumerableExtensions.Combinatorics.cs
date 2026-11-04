using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    private const int PowerSetMaxItems = 30;

    /// <summary>
    /// Yields every ordering of the items, in lexicographic order of positions: the source order comes first and its
    /// reverse last. Items are permuted by position, so equal items produce repeated permutations.
    /// </summary>
    /// <example><c>new[] { 1, 2, 3 }.Permutations()</c> yields [1,2,3], [1,3,2], [2,1,3], [2,3,1], [3,1,2], [3,2,1].</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items. Buffered when enumeration starts.</param>
    /// <returns>n! orderings, each a fresh list; one empty ordering for an empty sequence. Lazy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<IReadOnlyList<T>> Permutations<T>(this IEnumerable<T> source)
    {
        Check.NotNull(source);

        return PermutationsIterator(source);
    }

    /// <summary>
    /// Yields every subset of exactly <paramref name="size"/> items, keeping the source order inside each subset.
    /// </summary>
    /// <example><c>new[] { "a", "b", "c" }.Combinations(2)</c> yields [a,b], [a,c], [b,c].</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items. Buffered when enumeration starts.</param>
    /// <param name="size">How many items each subset has.</param>
    /// <returns>
    /// Each subset as a fresh list; one empty subset for size 0; nothing when <paramref name="size"/> exceeds the
    /// item count. Lazy.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is negative.</exception>
    public static IEnumerable<IReadOnlyList<T>> Combinations<T>(this IEnumerable<T> source, int size)
    {
        Check.NotNull(source);
        Check.NotNegative(size);

        return CombinationsIterator(source, size);
    }

    /// <summary>
    /// Yields every subset of the items, from the empty set to the full set, in increasing bitmask order
    /// (subset <c>i</c> contains item <c>k</c> when bit <c>k</c> of <c>i</c> is set).
    /// The items are read once, when this method is called, and there may be at most 30 of them (2^30 subsets).
    /// </summary>
    /// <example><c>new[] { 1, 2 }.PowerSet()</c> yields [], [1], [2], [1,2].</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <returns>2^n subsets, each a fresh list. Lazy after the initial read.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="source"/> has more than 30 items.</exception>
    public static IEnumerable<IReadOnlyList<T>> PowerSet<T>(this IEnumerable<T> source)
    {
        Check.NotNull(source);

        T[] items = source.ToArray();
        if (items.Length > PowerSetMaxItems)
        {
            throw new ArgumentException(
                $"PowerSet supports at most {PowerSetMaxItems} items; the sequence has {items.Length}.",
                nameof(source));
        }

        return PowerSetIterator(items);
    }

    private static IEnumerable<IReadOnlyList<T>> PermutationsIterator<T>(IEnumerable<T> source)
    {
        T[] items = source.ToArray();
        int[] positions = Enumerable.Range(0, items.Length).ToArray();

        do
        {
            yield return positions.Select(position => items[position]).ToArray();
        }
        while (AdvanceToNextPermutation(positions));
    }

    private static IEnumerable<IReadOnlyList<T>> CombinationsIterator<T>(IEnumerable<T> source, int size)
    {
        T[] items = source.ToArray();
        if (size > items.Length)
        {
            yield break;
        }

        int[] positions = Enumerable.Range(0, size).ToArray();

        do
        {
            yield return positions.Select(position => items[position]).ToArray();
        }
        while (AdvanceToNextCombination(positions, items.Length));
    }

    private static IEnumerable<IReadOnlyList<T>> PowerSetIterator<T>(T[] items)
    {
        long subsetCount = 1L << items.Length;
        for (long mask = 0; mask < subsetCount; mask++)
        {
            List<T> subset = new List<T>();
            for (int bit = 0; bit < items.Length; bit++)
            {
                if ((mask & (1L << bit)) != 0)
                {
                    subset.Add(items[bit]);
                }
            }

            yield return subset.ToArray();
        }
    }

    /// <summary>
    /// Rearranges <paramref name="positions"/> into the next lexicographic permutation.
    /// Returns <c>false</c> when the array is already the last one (descending).
    /// </summary>
    private static bool AdvanceToNextPermutation(int[] positions)
    {
        int pivot = positions.Length - 2;
        while (pivot >= 0 && positions[pivot] >= positions[pivot + 1])
        {
            pivot--;
        }

        if (pivot < 0)
        {
            return false;
        }

        int successor = positions.Length - 1;
        while (positions[successor] <= positions[pivot])
        {
            successor--;
        }

        (positions[pivot], positions[successor]) = (positions[successor], positions[pivot]);
        Array.Reverse(positions, pivot + 1, positions.Length - pivot - 1);
        return true;
    }

    /// <summary>
    /// Advances <paramref name="positions"/> (strictly increasing indexes into <paramref name="itemCount"/> items)
    /// to the next combination. Returns <c>false</c> when the last combination has been reached.
    /// </summary>
    private static bool AdvanceToNextCombination(int[] positions, int itemCount)
    {
        int index = positions.Length - 1;
        while (index >= 0 && positions[index] == itemCount - positions.Length + index)
        {
            index--;
        }

        if (index < 0)
        {
            return false;
        }

        positions[index]++;
        for (int next = index + 1; next < positions.Length; next++)
        {
            positions[next] = positions[next - 1] + 1;
        }

        return true;
    }
}
