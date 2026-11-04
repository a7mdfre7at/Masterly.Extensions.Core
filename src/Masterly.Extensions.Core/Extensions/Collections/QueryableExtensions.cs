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
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static IQueryable<T> WhereIf<T>(
        this IQueryable<T> source,
        bool condition,
        Expression<Func<T, bool>> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        return condition ? source.Where(predicate) : source;
    }
}
