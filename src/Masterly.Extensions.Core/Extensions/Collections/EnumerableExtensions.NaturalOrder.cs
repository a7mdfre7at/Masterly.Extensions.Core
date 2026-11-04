using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    /// <summary>
    /// Sorts strings in natural order, ignoring case: <c>"file2"</c> before <c>"file10"</c>, <c>"v1.2.9"</c> before
    /// <c>"v1.2.10"</c>. For a case-sensitive sort use <c>OrderBy(x => x, NaturalStringComparer.Ordinal)</c>.
    /// </summary>
    /// <example>
    /// <c>new[] { "img12.png", "img2.png", "IMG1.png" }.OrderByNatural()</c> → <c>IMG1.png, img2.png, img12.png</c>.
    /// </example>
    /// <param name="source">The strings; <c>null</c> entries sort first.</param>
    /// <returns>The strings in ascending natural order (a stable sort, like <c>OrderBy</c>).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IOrderedEnumerable<string> OrderByNatural(this IEnumerable<string> source)
    {
        return Check.NotNull(source).OrderBy(text => text, NaturalStringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Sorts strings in descending natural order, ignoring case: <c>"file10"</c> before <c>"file2"</c>.
    /// </summary>
    /// <param name="source">The strings; <c>null</c> entries sort last.</param>
    /// <returns>The strings in descending natural order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IOrderedEnumerable<string> OrderByNaturalDescending(this IEnumerable<string> source)
    {
        return Check.NotNull(source).OrderByDescending(text => text, NaturalStringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Sorts items by a string key in natural order, ignoring case.
    /// </summary>
    /// <example><c>files.OrderByNatural(f => f.Name)</c> puts <c>"Chapter 2"</c> before <c>"Chapter 10"</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="keySelector">Returns the text to sort by; <c>null</c> keys sort first.</param>
    /// <returns>The items in ascending natural order of their keys.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/> or <paramref name="keySelector"/> is <c>null</c>.
    /// </exception>
    public static IOrderedEnumerable<T> OrderByNatural<T>(this IEnumerable<T> source, Func<T, string?> keySelector)
    {
        Check.NotNull(source);
        Check.NotNull(keySelector);

        return source.OrderBy(keySelector, NaturalStringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Sorts items by a string key in descending natural order, ignoring case.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="keySelector">Returns the text to sort by; <c>null</c> keys sort last.</param>
    /// <returns>The items in descending natural order of their keys.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/> or <paramref name="keySelector"/> is <c>null</c>.
    /// </exception>
    public static IOrderedEnumerable<T> OrderByNaturalDescending<T>(
        this IEnumerable<T> source,
        Func<T, string?> keySelector)
    {
        Check.NotNull(source);
        Check.NotNull(keySelector);

        return source.OrderByDescending(keySelector, NaturalStringComparer.OrdinalIgnoreCase);
    }
}
