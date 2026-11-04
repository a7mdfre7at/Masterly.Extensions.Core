using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

/// <summary>
/// Extension methods for dictionaries.
/// </summary>
public static partial class DictionaryExtensions
{
    /// <summary>
    /// Creates a <typeparamref name="T"/> and copies each entry to the public writable property with the same name.
    /// Values are converted to the property type when needed ("42" → int, "Monday" → DayOfWeek, ...).
    /// Keys that match no property are ignored.
    /// </summary>
    /// <typeparam name="T">The type to create.</typeparam>
    /// <param name="source">The property values, keyed by property name.</param>
    /// <returns>The new object.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidCastException">A value cannot be converted to its property's type.</exception>
    /// <exception cref="FormatException">A text value is not in a valid format for its property's type ("abc" for an int).</exception>
    public static T ToObject<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(this IDictionary<string, object?> source)
        where T : class, new()
    {
        Check.NotNull(source);

        T result = new T();
        Type type = typeof(T);

        foreach (KeyValuePair<string, object?> entry in source)
        {
            PropertyInfo? property = type.GetProperty(entry.Key);
            if (property is null || !property.CanWrite || property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            property.SetValue(result, ValueConverter.ConvertTo(entry.Value, property.PropertyType));
        }

        return result;
    }

    /// <summary>
    /// Builds a URL query string such as <c>a=1&amp;b=x%20y</c>. Keys and values are percent-encoded,
    /// numbers use the invariant culture, <c>DateTime</c> / <c>DateTimeOffset</c> use the ISO 8601 round-trip
    /// format, <c>DateOnly</c> is written as <c>yyyy-MM-dd</c> and <c>TimeOnly</c> as <c>HH:mm:ss.FFFFFFF</c>.
    /// A <c>null</c> value is written as an empty value (<c>key=</c>). A collection value repeats the key
    /// (<c>ids=1&amp;ids=2</c>) and skips <c>null</c> items.
    /// <para>
    /// Values must be simple values or collections of simple values. <c>IFormattable</c> values use the invariant
    /// culture; any other value is written with its <c>ToString()</c>, which may depend on the current culture, and
    /// is not flattened (a <c>byte[]</c> is a collection, so each byte repeats the key).
    /// For nested objects use <c>object.ToQueryString()</c>, which writes <c>Address.City=...</c>.
    /// </para>
    /// </summary>
    /// <param name="source">The parameters.</param>
    /// <returns>The query string without a leading '?'. Empty for an empty dictionary.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">
    /// A collection value contains an item that is itself a collection (other than a string);
    /// the message names the key.
    /// </exception>
    public static string ToQueryString(this IDictionary<string, object?> source)
    {
        Check.NotNull(source);

        return string.Join(
            "&",
            source.SelectMany(entry => QueryStringFormatter.Pairs(entry.Key, entry.Value, nameof(source))));
    }

    /// <summary>
    /// Gets a value and casts it to <typeparamref name="T"/> in one step.
    /// </summary>
    /// <typeparam name="T">The expected value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The value, or <c>default</c> if the key is missing or the value is not a <typeparamref name="T"/>.</param>
    /// <returns><c>true</c> if the key exists and its value is a <typeparamref name="T"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static bool TryGetValue<T>(
        this IDictionary<string, object?> source,
        string key,
        [MaybeNullWhen(false)] out T value)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        if (source.TryGetValue(key, out object? rawValue) && rawValue is T typedValue)
        {
            value = typedValue;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <c>default</c> if the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <c>default</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue? GetOrDefault<TKey, TValue>(this Dictionary<TKey, TValue> source, TKey key)
        where TKey : notnull
    {
        return GetOrDefaultCore(source, key);
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <c>default</c> if the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <c>default</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue? GetOrDefault<TKey, TValue>(this IDictionary<TKey, TValue> source, TKey key)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        return source.TryGetValue(key, out TValue? value) ? value : default;
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <c>default</c> if the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <c>default</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue? GetOrDefault<TKey, TValue>(this IReadOnlyDictionary<TKey, TValue> source, TKey key)
    {
        return GetOrDefaultCore(source, key);
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or <c>default</c> if the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <c>default</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue? GetOrDefault<TKey, TValue>(this ConcurrentDictionary<TKey, TValue> source, TKey key)
        where TKey : notnull
    {
        return GetOrDefaultCore(source, key);
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or creates it with <paramref name="factory"/>, stores it and returns it.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="factory">Creates the value from the key. Called only when the key is missing.</param>
    /// <returns>The existing or new value.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static TValue GetOrAdd<TKey, TValue>(
        this IDictionary<TKey, TValue> source,
        TKey key,
        Func<TKey, TValue> factory)
    {
        Check.NotNull(source);
        Check.NotNull(key);
        Check.NotNull(factory);

        if (source.TryGetValue(key, out TValue? existing))
        {
            return existing;
        }

        TValue created = factory(key);
        source[key] = created;
        return created;
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or creates it with <paramref name="factory"/>, stores it and returns it.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="factory">Creates the value. Called only when the key is missing.</param>
    /// <returns>The existing or new value.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static TValue GetOrAdd<TKey, TValue>(this IDictionary<TKey, TValue> source, TKey key, Func<TValue> factory)
    {
        Check.NotNull(factory);

        return source.GetOrAdd(key, _ => factory());
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/>, or creates it with <paramref name="factory"/>, stores it and returns it.
    /// Thread-safe; under contention <paramref name="factory"/> may run more than once, but only one value is stored.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The concurrent dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="factory">Creates the value.</param>
    /// <returns>The existing or new value.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static TValue GetOrAdd<TKey, TValue>(
        this ConcurrentDictionary<TKey, TValue> source,
        TKey key,
        Func<TValue> factory)
        where TKey : notnull
    {
        Check.NotNull(source);
        Check.NotNull(key);
        Check.NotNull(factory);

        return source.GetOrAdd(key, _ => factory());
    }

    /// <summary>
    /// Combines two dictionaries into a new one. When a key exists in both, the value from
    /// <paramref name="other"/> wins — the usual "defaults, then overrides" pattern for settings.
    /// </summary>
    /// <example><c>Dictionary&lt;string, string&gt; settings = defaults.Merge(userSettings);</c></example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The base entries.</param>
    /// <param name="other">The overriding entries.</param>
    /// <returns>A new dictionary; neither input is changed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="other"/> is <c>null</c>.</exception>
    public static Dictionary<TKey, TValue> Merge<TKey, TValue>(
        this IEnumerable<KeyValuePair<TKey, TValue>> source,
        IEnumerable<KeyValuePair<TKey, TValue>> other)
        where TKey : notnull
    {
        return source.Merge(other, (key, existing, incoming) => incoming);
    }

    /// <summary>
    /// Combines two dictionaries into a new one, deciding with <paramref name="resolveConflict"/> what to keep
    /// when a key exists in both.
    /// </summary>
    /// <example><c>stockA.Merge(stockB, (sku, a, b) => a + b)</c> adds up quantities.</example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The base entries.</param>
    /// <param name="other">The entries to merge in.</param>
    /// <param name="resolveConflict">Returns the value to keep from (key, existing value, incoming value).</param>
    /// <returns>A new dictionary; neither input is changed.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static Dictionary<TKey, TValue> Merge<TKey, TValue>(
        this IEnumerable<KeyValuePair<TKey, TValue>> source,
        IEnumerable<KeyValuePair<TKey, TValue>> other,
        Func<TKey, TValue, TValue, TValue> resolveConflict)
        where TKey : notnull
    {
        Check.NotNull(source);
        Check.NotNull(other);
        Check.NotNull(resolveConflict);

        Dictionary<TKey, TValue> merged = new Dictionary<TKey, TValue>();
        foreach (KeyValuePair<TKey, TValue> entry in source)
        {
            merged[entry.Key] = entry.Value;
        }

        foreach (KeyValuePair<TKey, TValue> entry in other)
        {
            merged[entry.Key] = merged.TryGetValue(entry.Key, out TValue? existing)
                ? resolveConflict(entry.Key, existing, entry.Value)
                : entry.Value;
        }

        return merged;
    }

    /// <summary>
    /// Swaps keys and values: <c>{ "JO": "Jordan" }</c> becomes <c>{ "Jordan": "JO" }</c>.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type, which becomes the new key type.</typeparam>
    /// <param name="source">The entries.</param>
    /// <returns>A new dictionary from values to keys.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Two keys share a value, or a value is <c>null</c>.</exception>
    public static Dictionary<TValue, TKey> Invert<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source)
        where TValue : notnull
    {
        Check.NotNull(source);

        Dictionary<TValue, TKey> inverted = new Dictionary<TValue, TKey>();
        foreach (KeyValuePair<TKey, TValue> entry in source)
        {
            if (entry.Value is null || inverted.ContainsKey(entry.Value))
            {
                throw new ArgumentException(
                    $"Cannot invert: the value '{entry.Value}' is null or belongs to more than one key.",
                    nameof(source));
            }

            inverted.Add(entry.Value, entry.Key);
        }

        return inverted;
    }

    private static TValue? GetOrDefaultCore<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> source, TKey key)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        return source.TryGetValue(key, out TValue? value) ? value : default;
    }
}
