using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class DictionaryExtensions
{
    /// <summary>
    /// Finds the key closest to <paramref name="key"/> (case-insensitive), for "did you mean ...?" messages
    /// over settings, headers or command names. An exact key wins without scoring. Works on
    /// <c>Dictionary</c>, <c>IDictionary</c>, <c>IReadOnlyDictionary</c> and any sequence of pairs.
    /// </summary>
    /// <example><c>settings.GetClosestKey("tmeout")</c> returns <c>"timeout"</c>.</example>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The entries.</param>
    /// <param name="key">What the user typed.</param>
    /// <returns>The closest key with a similarity of at least 0.5, or <c>null</c> if none is close enough.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static string? GetClosestKey<TValue>(this IEnumerable<KeyValuePair<string, TValue>> source, string key)
    {
        return source.GetClosestKey(key, FuzzyMatching.DefaultMinSimilarity);
    }

    /// <summary>
    /// Finds the key closest to <paramref name="key"/> (case-insensitive). An exact key wins without scoring.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The entries.</param>
    /// <param name="key">What the user typed.</param>
    /// <param name="minSimilarity">The lowest acceptable similarity, from 0.0 to 1.0.</param>
    /// <returns>The closest key, or <c>null</c> if none reaches <paramref name="minSimilarity"/>.
    /// Ties go to the earliest entry.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minSimilarity"/> is outside 0.0–1.0.</exception>
    public static string? GetClosestKey<TValue>(
        this IEnumerable<KeyValuePair<string, TValue>> source,
        string key,
        double minSimilarity)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        return TryFindClosest(source, key, minSimilarity, out KeyValuePair<string, TValue> match) ? match.Key : null;
    }

    /// <summary>
    /// Gets the value under the key closest to <paramref name="key"/> (case-insensitive): a typo-tolerant
    /// lookup for settings, headers and command names. An exact key wins without scoring.
    /// </summary>
    /// <example><c>settings.GetClosest("tmeout")</c> returns the value stored under <c>"timeout"</c>.</example>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The entries.</param>
    /// <param name="key">What the user typed.</param>
    /// <returns>The value under the closest key with a similarity of at least 0.5, or the default of
    /// <typeparamref name="TValue"/> if none is close enough.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    public static TValue? GetClosest<TValue>(this IEnumerable<KeyValuePair<string, TValue>> source, string key)
    {
        return source.GetClosest(key, FuzzyMatching.DefaultMinSimilarity);
    }

    /// <summary>
    /// Gets the value under the key closest to <paramref name="key"/> (case-insensitive). An exact key wins
    /// without scoring.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The entries.</param>
    /// <param name="key">What the user typed.</param>
    /// <param name="minSimilarity">The lowest acceptable similarity, from 0.0 to 1.0.</param>
    /// <returns>The value under the closest key, or the default of <typeparamref name="TValue"/> if none reaches
    /// <paramref name="minSimilarity"/>. Ties go to the earliest entry.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="key"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minSimilarity"/> is outside 0.0–1.0.</exception>
    public static TValue? GetClosest<TValue>(
        this IEnumerable<KeyValuePair<string, TValue>> source,
        string key,
        double minSimilarity)
    {
        Check.NotNull(source);
        Check.NotNull(key);

        return TryFindClosest(source, key, minSimilarity, out KeyValuePair<string, TValue> match) ? match.Value : default;
    }

    // A real dictionary answers an exact key through its own comparer without being enumerated;
    // anything else is read once, and the exact key (ordinal) short-circuits the scoring.
    private static bool TryFindClosest<TValue>(
        IEnumerable<KeyValuePair<string, TValue>> source,
        string key,
        double minSimilarity,
        out KeyValuePair<string, TValue> match)
    {
        if (minSimilarity < 0.0 || minSimilarity > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(minSimilarity), minSimilarity, "Must be between 0.0 and 1.0.");
        }

        if (TryGetExact(source, key, out TValue exactValue))
        {
            match = new KeyValuePair<string, TValue>(key, exactValue);
            return true;
        }

        List<KeyValuePair<string, TValue>> entries = new List<KeyValuePair<string, TValue>>();
        foreach (KeyValuePair<string, TValue> entry in source)
        {
            if (entry.Key is null)
            {
                continue;
            }

            if (entry.Key == key)
            {
                match = entry;
                return true;
            }

            entries.Add(entry);
        }

        string? closest = entries.ConvertAll(entry => entry.Key).ClosestMatch(key, minSimilarity);
        if (closest is null)
        {
            match = default;
            return false;
        }

        match = entries.Find(entry => entry.Key == closest);
        return true;
    }

    private static bool TryGetExact<TValue>(
        IEnumerable<KeyValuePair<string, TValue>> source,
        string key,
        out TValue value)
    {
        if (source is IDictionary<string, TValue> dictionary)
        {
            // '!' is safe: a found entry's value is a TValue; a default TValue is only observable when found is false.
            return dictionary.TryGetValue(key, out value!);
        }

        if (source is IReadOnlyDictionary<string, TValue> readOnlyDictionary)
        {
            // '!' is safe: same as above.
            return readOnlyDictionary.TryGetValue(key, out value!);
        }

        value = default!;
        return false;
    }
}
