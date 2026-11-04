using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    private const double DefaultMinSimilarity = 0.5;

    /// <summary>
    /// Renders the items as a box-drawn text table for consoles and logs: one column per public property,
    /// numbers right-aligned. A sequence of simple values (numbers, strings, ...) gets a single "Value" column.
    /// </summary>
    /// <example>
    /// <code>
    /// ┌───────┬─────┐
    /// │ Name  │ Age │
    /// ├───────┼─────┤
    /// │ Ahmad │  30 │
    /// └───────┴─────┘
    /// </code>
    /// </example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <returns>The table text, using <see cref="Environment.NewLine"/> between lines.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static string ToTable<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(this IEnumerable<T> source)
    {
        Check.NotNull(source);

        return TableRenderer.RenderBox(source);
    }

    /// <summary>
    /// Renders the items as a Markdown table (GitHub style) with numeric columns right-aligned —
    /// paste it into a README, a pull request or a chat message.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <returns>The Markdown table. Pipe characters inside cells are escaped.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static string ToMarkdownTable<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(this IEnumerable<T> source)
    {
        Check.NotNull(source);

        return TableRenderer.RenderMarkdown(source);
    }

    /// <summary>
    /// Renders a tree with branch lines, like the <c>tree</c> command.
    /// </summary>
    /// <example>
    /// <code>
    /// root.ToTreeString(n => n.Children, n => n.Name)
    /// // src
    /// // ├── Strings
    /// // │   └── Casing.cs
    /// // └── Tasks
    /// </code>
    /// </example>
    /// <typeparam name="T">The node type.</typeparam>
    /// <param name="root">The root node.</param>
    /// <param name="childrenSelector">Returns a node's children (<c>null</c> means none).</param>
    /// <param name="labelSelector">Returns the text shown for a node.</param>
    /// <returns>The tree text, using <see cref="Environment.NewLine"/> between lines.</returns>
    /// <exception cref="ArgumentNullException">A selector is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">The tree is deeper than 1000 levels (usually a cycle).</exception>
    public static string ToTreeString<T>(
        this T root,
        Func<T, IEnumerable<T>?> childrenSelector,
        Func<T, string?> labelSelector)
    {
        return new[] { root }.ToTreeString(childrenSelector, labelSelector);
    }

    /// <summary>
    /// Renders several trees (a forest) one after another, each with branch lines.
    /// </summary>
    /// <typeparam name="T">The node type.</typeparam>
    /// <param name="roots">The root nodes.</param>
    /// <param name="childrenSelector">Returns a node's children (<c>null</c> means none).</param>
    /// <param name="labelSelector">Returns the text shown for a node.</param>
    /// <returns>The tree text, using <see cref="Environment.NewLine"/> between lines.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">A tree is deeper than 1000 levels (usually a cycle).</exception>
    public static string ToTreeString<T>(
        this IEnumerable<T> roots,
        Func<T, IEnumerable<T>?> childrenSelector,
        Func<T, string?> labelSelector)
    {
        Check.NotNull(roots);
        Check.NotNull(childrenSelector);
        Check.NotNull(labelSelector);

        return TreeRenderer.Render(roots, childrenSelector, labelSelector);
    }

    /// <summary>
    /// Groups runs of consecutive items with the same key. Unlike GroupBy, a key that comes back later
    /// starts a new group, and the order is kept: [A, A, B, A] → (A: 2 items), (B: 1), (A: 1).
    /// </summary>
    /// <example><c>logLines.GroupAdjacent(l => l.Timestamp.Date)</c> splits a log into days.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="keySelector">Returns an item's key.</param>
    /// <returns>Each run with its key, in order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="keySelector"/> is <c>null</c>.</exception>
    public static IEnumerable<(TKey Key, IReadOnlyList<T> Items)> GroupAdjacent<T, TKey>(
        this IEnumerable<T> source,
        Func<T, TKey> keySelector)
    {
        Check.NotNull(source);
        Check.NotNull(keySelector);

        return GroupAdjacentIterator(source, keySelector, EqualityComparer<TKey>.Default);
    }

    /// <summary>
    /// Finds the candidate most similar to <paramref name="input"/> (case-insensitive), for
    /// "did you mean ...?" messages. Uses <see cref="StringExtensions.Similarity"/>.
    /// </summary>
    /// <example><c>commands.ClosestMatch("statsu")</c> returns <c>"status"</c>.</example>
    /// <param name="candidates">The known values.</param>
    /// <param name="input">What the user typed.</param>
    /// <returns>The closest candidate with a similarity of at least 0.5, or <c>null</c> if none is close enough.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates"/> or <paramref name="input"/> is <c>null</c>.</exception>
    public static string? ClosestMatch(this IEnumerable<string> candidates, string input)
    {
        return candidates.ClosestMatch(input, DefaultMinSimilarity);
    }

    /// <summary>
    /// Finds the candidate most similar to <paramref name="input"/> (case-insensitive).
    /// </summary>
    /// <param name="candidates">The known values. <c>null</c> items are skipped.</param>
    /// <param name="input">What the user typed.</param>
    /// <param name="minSimilarity">The lowest acceptable similarity, from 0.0 to 1.0.</param>
    /// <returns>The closest candidate, or <c>null</c> if none reaches <paramref name="minSimilarity"/>.
    /// Ties go to the earliest candidate.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates"/> or <paramref name="input"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minSimilarity"/> is outside 0.0–1.0.</exception>
    public static string? ClosestMatch(this IEnumerable<string> candidates, string input, double minSimilarity)
    {
        Check.NotNull(candidates);
        Check.NotNull(input);
        if (minSimilarity < 0.0 || minSimilarity > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(minSimilarity), minSimilarity, "Must be between 0.0 and 1.0.");
        }

        string? best = null;
        double bestScore = minSimilarity;
        foreach (string candidate in candidates.Where(candidate => candidate is not null))
        {
            double score = candidate.Similarity(input, ignoreCase: true);
            if (score > bestScore || (best is null && score >= bestScore))
            {
                best = candidate;
                bestScore = score;
            }
        }

        return best;
    }

    private static IEnumerable<(TKey Key, IReadOnlyList<T> Items)> GroupAdjacentIterator<T, TKey>(
        IEnumerable<T> source,
        Func<T, TKey> keySelector,
        IEqualityComparer<TKey> comparer)
    {
        List<T>? run = null;

        // '!' is safe: runKey is only read while a run exists, and every run starts by assigning it.
        TKey runKey = default!;

        foreach (T item in source)
        {
            TKey key = keySelector(item);
            if (run is not null && comparer.Equals(runKey, key))
            {
                run.Add(item);
                continue;
            }

            if (run is not null)
            {
                yield return (runKey, run);
            }

            run = new List<T> { item };
            runKey = key;
        }

        if (run is not null)
        {
            yield return (runKey, run);
        }
    }
}
