using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    /// <summary>
    /// Takes one page of items and counts the total, ready to return from an API.
    /// </summary>
    /// <example><c>Page&lt;Order&gt; page = orders.ToPage(pageNumber: 2, pageSize: 20);</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">All items, already sorted.</param>
    /// <param name="pageNumber">The 1-based page number. A page past the end (including one so large that its offset
    /// does not fit in an <see cref="int"/>) is returned with no items and the real total.</param>
    /// <param name="pageSize">The maximum number of items per page.</param>
    /// <returns>The page with its totals.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="pageNumber"/> or <paramref name="pageSize"/> is below 1.
    /// </exception>
    public static Page<T> ToPage<T>(this IEnumerable<T> source, int pageNumber, int pageSize)
    {
        Check.NotNull(source);
        Check.Positive(pageNumber);
        Check.Positive(pageSize);

        IReadOnlyCollection<T> items = source as IReadOnlyCollection<T> ?? source.ToList();
        long offset = (long)(pageNumber - 1) * pageSize;
        IReadOnlyList<T> pageItems = offset >= items.Count
            ? Array.Empty<T>()
            : items.Skip((int)offset).Take(pageSize).ToList();

        return new Page<T>(pageItems, pageNumber, pageSize, items.Count);
    }

    /// <summary>
    /// Sorts by a text specification such as <c>"lastName desc, age"</c> or <c>"-createdAt"</c>, as received in an
    /// API's <c>?sort=</c> parameter. Property names are case-insensitive and may be nested (<c>"address.city"</c>).
    /// Only public readable properties of a comparable type are accepted, so the text cannot run code.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Without an allow-list a client can sort by <em>any</em> public property, including nested navigation paths,
    /// and so learn the relative order of values it is not shown (for example <c>"owner.passwordHash"</c>). For
    /// request input use the overload that takes <c>allowedProperties</c>.
    /// </para>
    /// <para>
    /// A comparable type is a number, enum, string, date or time, <see cref="Guid"/>, a type that implements
    /// <see cref="IComparable"/>, or one that implements <see cref="IComparable{T}"/> for itself, also through a base
    /// type or interface (<c>IComparable&lt;in T&gt;</c> is contravariant); nullable forms of these are accepted too. A
    /// property typed <see cref="object"/> is accepted and its values are compared when the result is enumerated, so
    /// they must be mutually comparable then. Navigation objects and collections are rejected.
    /// </para>
    /// <para>
    /// When a nested path meets a <c>null</c> navigation (<c>"address.city"</c> with no address), the key is treated
    /// as <c>null</c> and sorts first in ascending order. An exact-case property name wins over other casings, and a
    /// property hidden with <c>new</c> resolves to the most-derived one.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="sort">Comma-separated clauses: a property name, then optional <c>asc</c>/<c>desc</c>, or a leading
    /// <c>-</c> for descending. <c>null</c> or white space leaves the order unchanged.</param>
    /// <returns>The sorted items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">A clause cannot be read, a direction is unknown, or a property is unknown,
    /// ambiguous or not comparable. The message names the rejected property but does not list the type's
    /// properties.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static IEnumerable<T> SortBy<T>(this IEnumerable<T> source, string? sort)
    {
        Check.NotNull(source);

        return string.IsNullOrWhiteSpace(sort)
            ? source
            : SortExpressionBuilder.Apply(source.AsQueryable(), sort, allowList: null);
    }

    /// <summary>
    /// Sorts by a text specification such as <c>"lastName desc, age"</c>, accepting only the listed property names
    /// or nested paths. Use this overload for a sort that comes from a request.
    /// </summary>
    /// <example><c>people.SortBy(sort, "name", "age", "address.city")</c></example>
    /// <remarks>
    /// <para>
    /// Every entry of <paramref name="allowedProperties"/> is resolved to its property path on <typeparamref name="T"/>
    /// when the method is called, even when <paramref name="sort"/> is <c>null</c> or white space, and the path must
    /// end at a property of a comparable type, as described on <see cref="SortBy{T}(IEnumerable{T}, string?)"/>. So a
    /// stale, misspelled or non-sortable entry (such as a navigation object or a collection) fails at once. Each
    /// clause is resolved with the same rules and is accepted only when it names the same property path as an entry,
    /// as a whole path (allowing <c>"address.city"</c> does not allow <c>"address.zip"</c>). Names are looked up
    /// case-insensitively with an exact-case match preferred, so a different casing of an allowed property is
    /// accepted, but a different property whose name differs only by case is not.
    /// </para>
    /// <para>
    /// A <c>null</c> navigation in a nested path sorts first in ascending order.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="sort">Comma-separated clauses: a property name, then optional <c>asc</c>/<c>desc</c>, or a leading
    /// <c>-</c> for descending. <c>null</c> or white space leaves the order unchanged.</param>
    /// <param name="allowedProperties">The property names or dotted paths a clause may use. An empty list allows
    /// none.</param>
    /// <returns>The sorted items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="allowedProperties"/> is
    /// <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="allowedProperties"/> contains a <c>null</c> or blank name,
    /// a name that does not resolve to exactly one readable public property path on <typeparamref name="T"/>, or a
    /// name whose property is not of a comparable type (parameter <c>allowedProperties</c>); or a clause cannot be
    /// read, a direction is unknown, or a property is not allowed, unknown or ambiguous (parameter <c>sort</c>; the
    /// message lists the allowed names).</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static IEnumerable<T> SortBy<T>(this IEnumerable<T> source, string? sort, params string[] allowedProperties)
    {
        Check.NotNull(source);
        SortExpressionBuilder.AllowList allowed = SortExpressionBuilder.CreateAllowList(typeof(T), allowedProperties);

        return string.IsNullOrWhiteSpace(sort)
            ? source
            : SortExpressionBuilder.Apply(source.AsQueryable(), sort, allowed);
    }
}
