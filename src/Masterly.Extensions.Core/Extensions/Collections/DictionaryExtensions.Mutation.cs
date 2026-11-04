using System.Collections.Concurrent;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class DictionaryExtensions
{
    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <paramref name="defaultValue"/> if the key is missing.
    /// </summary>
    /// <example><c>settings.GetOrDefault("theme", "light")</c></example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="defaultValue">The value to return when the key is missing.</param>
    /// <returns>The stored value, or <paramref name="defaultValue"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue GetOrDefault<TKey, TValue>(this Dictionary<TKey, TValue> source, TKey key, TValue defaultValue)
        where TKey : notnull
    {
        return GetOrDefaultCore(source, key, defaultValue);
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <paramref name="defaultValue"/> if the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="defaultValue">The value to return when the key is missing.</param>
    /// <returns>The stored value, or <paramref name="defaultValue"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue GetOrDefault<TKey, TValue>(
        this IDictionary<TKey, TValue> source,
        TKey key,
        TValue defaultValue)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        return source.TryGetValue(key, out TValue? value) ? value : defaultValue;
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <paramref name="defaultValue"/> if the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="defaultValue">The value to return when the key is missing.</param>
    /// <returns>The stored value, or <paramref name="defaultValue"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue GetOrDefault<TKey, TValue>(
        this IReadOnlyDictionary<TKey, TValue> source,
        TKey key,
        TValue defaultValue)
    {
        return GetOrDefaultCore(source, key, defaultValue);
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <paramref name="defaultValue"/> if the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="defaultValue">The value to return when the key is missing.</param>
    /// <returns>The stored value, or <paramref name="defaultValue"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue GetOrDefault<TKey, TValue>(
        this ConcurrentDictionary<TKey, TValue> source,
        TKey key,
        TValue defaultValue)
        where TKey : notnull
    {
        return GetOrDefaultCore(source, key, defaultValue);
    }

    /// <summary>
    /// Adds 1 to the count stored under <paramref name="key"/>; a missing key starts from 0.
    /// Only <c>int</c> counters are supported (an extension on <c>IDictionary&lt;TKey, long&gt;</c> would not
    /// be callable here). Not thread-safe, even on a <c>ConcurrentDictionary</c>.
    /// </summary>
    /// <example><c>hits.Increment(url)</c></example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="source">The counters.</param>
    /// <param name="key">The counter to bump.</param>
    /// <returns>The new count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static int Increment<TKey>(this IDictionary<TKey, int> source, TKey key)
    {
        return source.Increment(key, 1);
    }

    /// <summary>
    /// Adds <paramref name="by"/> to the count stored under <paramref name="key"/>; a missing key starts from 0.
    /// Only <c>int</c> counters are supported. Not thread-safe, even on a <c>ConcurrentDictionary</c>.
    /// </summary>
    /// <example><c>totals.Increment(sku, quantity)</c></example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="source">The counters.</param>
    /// <param name="key">The counter to bump.</param>
    /// <param name="by">The amount to add; may be negative.</param>
    /// <returns>The new count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static int Increment<TKey>(this IDictionary<TKey, int> source, TKey key, int by)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        int count = (source.TryGetValue(key, out int current) ? current : 0) + by;
        source[key] = count;
        return count;
    }

    /// <summary>
    /// Removes every entry that matches <paramref name="predicate"/>.
    /// </summary>
    /// <example><c>cache.RemoveWhere((key, entry) => entry.ExpiresAt &lt; now)</c></example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="predicate">Decides from (key, value) whether to remove the entry.</param>
    /// <returns>How many entries were removed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="predicate"/> is <c>null</c>.</exception>
    public static int RemoveWhere<TKey, TValue>(
        this IDictionary<TKey, TValue> source,
        Func<TKey, TValue, bool> predicate)
    {
        Check.NotNull(source);
        Check.NotNull(predicate);

        List<TKey> keysToRemove = source
            .Where(entry => predicate(entry.Key, entry.Value))
            .Select(entry => entry.Key)
            .ToList();

        foreach (TKey key in keysToRemove)
        {
            source.Remove(key);
        }

        return keysToRemove.Count;
    }

    /// <summary>
    /// Stores <paramref name="addValue"/> when the key is missing, otherwise replaces the stored value with the
    /// result of <paramref name="updateValueFactory"/> — the same contract as
    /// <c>ConcurrentDictionary.AddOrUpdate</c>, for plain dictionaries.
    /// </summary>
    /// <example><c>lastSeen.AddOrUpdate(userId, now, (id, previous) => previous &gt; now ? previous : now)</c></example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="addValue">The value to store when the key is missing.</param>
    /// <param name="updateValueFactory">Builds the new value from (key, existing value) when the key exists.</param>
    /// <returns>The value now stored under <paramref name="key"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/>, <paramref name="key"/> or <paramref name="updateValueFactory"/> is <c>null</c>.
    /// </exception>
    public static TValue AddOrUpdate<TKey, TValue>(
        this IDictionary<TKey, TValue> source,
        TKey key,
        TValue addValue,
        Func<TKey, TValue, TValue> updateValueFactory)
    {
        Check.NotNull(source);
        Check.NotNull(key);
        Check.NotNull(updateValueFactory);

        TValue stored = source.TryGetValue(key, out TValue? existing) ? updateValueFactory(key, existing) : addValue;
        source[key] = stored;
        return stored;
    }

    private static TValue GetOrDefaultCore<TKey, TValue>(
        IReadOnlyDictionary<TKey, TValue> source,
        TKey key,
        TValue defaultValue)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        return source.TryGetValue(key, out TValue? value) ? value : defaultValue;
    }
}
