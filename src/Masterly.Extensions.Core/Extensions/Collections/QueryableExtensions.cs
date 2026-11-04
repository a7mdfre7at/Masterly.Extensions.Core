using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Masterly.Extensions.Core.Internal;

namespace System.Linq;

/// <summary>
/// Extension methods for <see cref="IQueryable{T}"/>. These keep the filter as an expression,
/// so ORMs such as Entity Framework still translate it to SQL.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Filters the query only when <paramref name="condition"/> is <c>true</c>.
    /// </summary>
    /// <example><c>db.Orders.WhereIf(customerId is not null, o => o.CustomerId == customerId)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="condition">Whether to apply the filter.</param>
    /// <param name="predicate">The filter expression.</param>
    /// <returns>The filtered query, or the original one when the condition is <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.
    /// </exception>
    public static IQueryable<T> WhereIf<T>(
        this IQueryable<T> source,
        bool condition,
        Expression<Func<T, bool>> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        return condition ? source.Where(predicate) : source;
    }

    /// <summary>
    /// Takes one page and counts the total, as two database queries (COUNT, then OFFSET/FETCH) with Entity Framework.
    /// When the requested page starts at or past the total, only the COUNT query runs.
    /// </summary>
    /// <example><c>Page&lt;Order&gt; page = db.Orders.SortBy(sort).ToPage(pageNumber, 20);</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The query, already sorted (paging an unsorted query gives unstable pages).</param>
    /// <param name="pageNumber">The 1-based page number. A page past the end (including one so large that its offset
    /// does not fit in an <see cref="int"/>) is returned with no items and the real total.</param>
    /// <param name="pageSize">The maximum number of items per page.</param>
    /// <returns>The page with its totals.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="pageNumber"/> or <paramref name="pageSize"/> is below 1.
    /// </exception>
    public static Page<T> ToPage<T>(this IQueryable<T> source, int pageNumber, int pageSize)
    {
        Check.NotNull(source);
        Check.Positive(pageNumber);
        Check.Positive(pageSize);

        int totalCount = source.Count();
        long offset = (long)(pageNumber - 1) * pageSize;
        IReadOnlyList<T> items = offset >= totalCount
            ? Array.Empty<T>()
            : source.Skip((int)offset).Take(pageSize).ToList();

        return new Page<T>(items, pageNumber, pageSize, totalCount);
    }

    /// <summary>
    /// Sorts the query by a text specification such as <c>"lastName desc, age"</c> or <c>"-createdAt"</c>, as received
    /// in an API's <c>?sort=</c> parameter. The sort is built as an expression, so Entity Framework runs it in SQL.
    /// Only public readable properties of a comparable type are accepted, case-insensitive and nested with dots, so
    /// the text cannot inject code.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Without an allow-list a client can sort by <em>any</em> public property, including nested navigation paths,
    /// and so learn the relative order of values it is not shown (for example <c>"owner.passwordHash"</c>, which
    /// Entity Framework turns into a JOIN and ORDER BY). For request input use the overload that takes
    /// <c>allowedProperties</c>.
    /// </para>
    /// <para>
    /// A comparable type is a number, enum, string, date or time, <see cref="Guid"/>, a type that implements
    /// <see cref="IComparable"/>, or one that implements <see cref="IComparable{T}"/> for itself, also through a base
    /// type or interface (<c>IComparable&lt;in T&gt;</c> is contravariant); nullable forms of these are accepted too. A
    /// property typed <see cref="object"/> is accepted and its values are compared when the query runs, so they must
    /// be mutually comparable then. Navigation objects and collections are rejected.
    /// </para>
    /// <para>
    /// A nested path is guarded against <c>null</c> navigations
    /// (<c>item.Address == null ? null : item.Address.City</c>), so in-memory queries sort a missing value first in
    /// ascending order; ORMs translate the guard. An exact-case property name wins over other casings, and a property
    /// hidden with <c>new</c> resolves to the most-derived one.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="sort">Comma-separated clauses: a property name, then optional <c>asc</c>/<c>desc</c>, or a leading
    /// <c>-</c> for descending. <c>null</c> or white space leaves the query unchanged.</param>
    /// <returns>The sorted query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">A clause cannot be read, a direction is unknown, or a property is unknown,
    /// ambiguous or not comparable. The message names the rejected property but does not list the type's
    /// properties.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static IQueryable<T> SortBy<T>(this IQueryable<T> source, string? sort)
    {
        Check.NotNull(source);

        return string.IsNullOrWhiteSpace(sort)
            ? source
            : SortExpressionBuilder.Apply(source, sort, allowList: null);
    }

    /// <summary>
    /// Sorts the query by a text specification such as <c>"lastName desc, age"</c>, accepting only the listed property
    /// names or nested paths. Use this overload for a sort that comes from a request.
    /// </summary>
    /// <example><c>db.Orders.SortBy(sort, "createdAt", "total", "customer.name")</c></example>
    /// <remarks>
    /// <para>
    /// Every entry of <paramref name="allowedProperties"/> is resolved to its property path on <typeparamref name="T"/>
    /// when the method is called, even when <paramref name="sort"/> is <c>null</c> or white space, and the path must
    /// end at a property of a comparable type, as described on <see cref="SortBy{T}(IQueryable{T}, string?)"/>. So a
    /// stale, misspelled or non-sortable entry (such as a navigation object or a collection) fails at once. Each
    /// clause is resolved with the same rules and is accepted only when it names the same property path as an entry,
    /// as a whole path (allowing <c>"customer.name"</c> does not allow <c>"customer.email"</c>). Names are looked up
    /// case-insensitively with an exact-case match preferred, so a different casing of an allowed property is
    /// accepted, but a different property whose name differs only by case is not.
    /// </para>
    /// <para>
    /// A nested path is guarded against <c>null</c> navigations.
    /// </para>
    /// </remarks>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="sort">Comma-separated clauses: a property name, then optional <c>asc</c>/<c>desc</c>, or a leading
    /// <c>-</c> for descending. <c>null</c> or white space leaves the query unchanged.</param>
    /// <param name="allowedProperties">The property names or dotted paths a clause may use. An empty list allows
    /// none.</param>
    /// <returns>The sorted query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="allowedProperties"/> is
    /// <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="allowedProperties"/> contains a <c>null</c> or blank name,
    /// a name that does not resolve to exactly one readable public property path on <typeparamref name="T"/>, or a
    /// name whose property is not of a comparable type (parameter <c>allowedProperties</c>); or a clause cannot be
    /// read, a direction is unknown, or a property is not allowed, unknown or ambiguous (parameter <c>sort</c>; the
    /// message lists the allowed names).</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static IQueryable<T> SortBy<T>(this IQueryable<T> source, string? sort, params string[] allowedProperties)
    {
        Check.NotNull(source);
        SortExpressionBuilder.AllowList allowed = SortExpressionBuilder.CreateAllowList(typeof(T), allowedProperties);

        return string.IsNullOrWhiteSpace(sort)
            ? source
            : SortExpressionBuilder.Apply(source, sort, allowed);
    }
}
