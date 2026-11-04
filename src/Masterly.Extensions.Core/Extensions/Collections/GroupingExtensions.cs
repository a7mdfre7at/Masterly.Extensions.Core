using System.Collections.Generic;
using Masterly.Extensions.Core.Internal;

namespace System.Linq;

/// <summary>
/// Extension methods for <see cref="IGrouping{TKey, TElement}"/>.
/// </summary>
public static class GroupingExtensions
{
    /// <summary>
    /// Deconstructs a group into its key and its items, so <c>GroupBy</c> results can be unpacked in a loop:
    /// <c>foreach (var (status, orders) in orders.GroupBy(o => o.Status)) { ... }</c>.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TElement">The item type.</typeparam>
    /// <param name="grouping">The group.</param>
    /// <param name="key">The group's key.</param>
    /// <param name="items">The group's items (the group itself).</param>
    /// <exception cref="ArgumentNullException"><paramref name="grouping"/> is <c>null</c>.</exception>
    public static void Deconstruct<TKey, TElement>(
        this IGrouping<TKey, TElement> grouping,
        out TKey key,
        out IEnumerable<TElement> items)
    {
        Check.NotNull(grouping);

        key = grouping.Key;
        items = grouping;
    }
}
