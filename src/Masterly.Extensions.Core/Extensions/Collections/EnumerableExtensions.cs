using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <summary>
/// Extension methods for <see cref="IEnumerable{T}"/>.
/// </summary>
public static partial class EnumerableExtensions
{
    /// <summary>
    /// Produces the set union of the sequence and a single item.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="item">The item to add to the union.</param>
    /// <returns>The distinct items of both inputs.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<TSource> Union<TSource>(this IEnumerable<TSource> source, TSource item)
    {
        Check.NotNull(source);

        return source.Union(new[] { item });
    }

    /// <summary>
    /// Checks whether the sequence has no items.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns><c>true</c> if the sequence is empty.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static bool IsEmpty<TSource>(this IEnumerable<TSource> source)
    {
        Check.NotNull(source);

        return !source.Any();
    }

    /// <summary>
    /// Splits an array into chunks of at most <paramref name="size"/> items. The last chunk may be smaller.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The array.</param>
    /// <param name="size">The maximum chunk size. Must be greater than zero.</param>
    /// <returns>The chunks, in order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is zero or negative.</exception>
    public static IEnumerable<IEnumerable<TSource>> Split<TSource>(this TSource[] source, int size)
    {
        Check.NotNull(source);
        Check.Positive(size);

        return SplitIterator(source, size);
    }

    /// <summary>
    /// Checks whether the sequence contains at least one of the <paramref name="target"/> items.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The items to look for. May contain <c>null</c>.</param>
    /// <returns><c>true</c> if any item appears in both.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool MatchAny<TSource>(this IEnumerable<TSource> source, params TSource[] target)
    {
        return source.MatchAny(target, EqualityComparer<TSource>.Default);
    }

    /// <summary>
    /// Checks whether the sequence contains at least one of the <paramref name="target"/> items.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The items to look for.</param>
    /// <param name="comparer">How to compare items, or <c>null</c> for the default.</param>
    /// <returns><c>true</c> if any item appears in both.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool MatchAny<TSource>(
        this IEnumerable<TSource> source,
        IEnumerable<TSource> target,
        IEqualityComparer<TSource>? comparer)
    {
        Check.NotNull(source);
        Check.NotNull(target);

        HashSet<TSource> targetSet = new HashSet<TSource>(target, comparer);
        return source.Any(targetSet.Contains);
    }

    /// <summary>
    /// Checks whether both sequences hold the same items the same number of times, in any order.
    /// </summary>
    /// <example><c>new[] { 1, 2, 2 }.MatchAll(2, 1, 2)</c> is <c>true</c>; <c>new[] { 1, 1 }.MatchAll(1, 2)</c> is <c>false</c>.</example>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The items to compare with.</param>
    /// <returns><c>true</c> if both hold the same items with the same counts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool MatchAll<TSource>(this IEnumerable<TSource> source, params TSource[] target)
    {
        return source.MatchAll(target, EqualityComparer<TSource>.Default);
    }

    /// <summary>
    /// Checks whether both sequences hold the same items the same number of times, in any order.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The items to compare with.</param>
    /// <param name="comparer">How to compare items, or <c>null</c> for the default.</param>
    /// <returns><c>true</c> if both hold the same items with the same counts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool MatchAll<TSource>(
        this IEnumerable<TSource> source,
        IEnumerable<TSource> target,
        IEqualityComparer<TSource>? comparer)
    {
        Check.NotNull(source);
        Check.NotNull(target);

        Dictionary<NullSafeKey<TSource>, int> counts =
            new Dictionary<NullSafeKey<TSource>, int>(new NullSafeKeyComparer<TSource>(comparer));

        foreach (TSource item in source)
        {
            NullSafeKey<TSource> key = new NullSafeKey<TSource>(item);
            counts[key] = counts.TryGetValue(key, out int count) ? count + 1 : 1;
        }

        foreach (TSource item in target)
        {
            NullSafeKey<TSource> key = new NullSafeKey<TSource>(item);
            if (!counts.TryGetValue(key, out int count) || count == 0)
            {
                return false;
            }

            counts[key] = count - 1;
        }

        return counts.Values.All(count => count == 0);
    }

    /// <summary>
    /// Checks whether every item of the sequence appears in <paramref name="target"/>.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The allowed items.</param>
    /// <returns><c>true</c> if all source items are in the target (also for an empty source).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool AllIn<TSource>(this IEnumerable<TSource> source, params TSource[] target)
    {
        return source.AllIn(target, EqualityComparer<TSource>.Default);
    }

    /// <summary>
    /// Checks whether every item of the sequence appears in <paramref name="target"/>.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The allowed items.</param>
    /// <param name="comparer">How to compare items, or <c>null</c> for the default.</param>
    /// <returns><c>true</c> if all source items are in the target (also for an empty source).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool AllIn<TSource>(
        this IEnumerable<TSource> source,
        IEnumerable<TSource> target,
        IEqualityComparer<TSource>? comparer)
    {
        Check.NotNull(source);
        Check.NotNull(target);

        HashSet<TSource> targetSet = new HashSet<TSource>(target, comparer);
        return source.All(targetSet.Contains);
    }

    /// <summary>
    /// Checks whether the sequence contains every one of the <paramref name="target"/> items.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The required items.</param>
    /// <returns><c>true</c> if every target item is in the sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool ContainsAll<T>(this IEnumerable<T> source, params T[] target)
    {
        return source.ContainsAll(target, EqualityComparer<T>.Default);
    }

    /// <summary>
    /// Checks whether the sequence contains every one of the <paramref name="target"/> items.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="target">The required items.</param>
    /// <param name="comparer">How to compare items, or <c>null</c> for the default.</param>
    /// <returns><c>true</c> if every target item is in the sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="target"/> is <c>null</c>.</exception>
    public static bool ContainsAll<T>(this IEnumerable<T> source, IEnumerable<T> target, IEqualityComparer<T>? comparer)
    {
        Check.NotNull(source);
        Check.NotNull(target);

        return target.AllIn(source, comparer);
    }

    /// <summary>
    /// Renders the items as an HTML table: one column per public readable property, one row per item.
    /// Header names and cell values are HTML-encoded.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <returns>A <c>&lt;table&gt;</c> element as a string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static string ToHtmlTable<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TSource>(this IEnumerable<TSource> source)
    {
        Check.NotNull(source);

        PropertyInfo[] properties = typeof(TSource).GetProperties()
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .ToArray();

        StringBuilder html = new StringBuilder("<table><thead><tr>");
        foreach (PropertyInfo property in properties)
        {
            html.Append($"<th>{WebUtility.HtmlEncode(property.Name)}</th>");
        }

        html.Append("</tr></thead><tbody>");
        foreach (TSource item in source)
        {
            html.Append("<tr>");
            foreach (PropertyInfo property in properties)
            {
                string? cell = Convert.ToString(property.GetValue(item), CultureInfo.CurrentCulture);
                html.Append($"<td>{WebUtility.HtmlEncode(cell)}</td>");
            }

            html.Append("</tr>");
        }

        html.Append("</tbody></table>");
        return html.ToString();
    }

    private static IEnumerable<IEnumerable<TSource>> SplitIterator<TSource>(TSource[] source, int size)
    {
        for (int offset = 0; offset < source.Length; offset += size)
        {
            int length = Math.Min(size, source.Length - offset);
            TSource[] chunk = new TSource[length];
            Array.Copy(source, offset, chunk, 0, length);
            yield return chunk;
        }
    }
}
