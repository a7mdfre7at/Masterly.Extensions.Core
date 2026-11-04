using System.Collections.Generic;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const char DefaultPairSeparator = ';';
    private const char DefaultKeyValueSeparator = '=';

    /// <summary>
    /// Parses connection-string style text (<c>"Server=x;Database=y"</c>) into a dictionary with
    /// case-insensitive keys. Keys and values are trimmed, empty segments are skipped, a segment without
    /// <c>=</c> becomes a key with an empty value, and when a key repeats the last value wins.
    /// </summary>
    /// <example><c>"Server=db; Database=app".ParseKeyValuePairs()["database"]</c> returns <c>"app"</c>.</example>
    /// <param name="text">The text to parse.</param>
    /// <returns>The parsed pairs, keyed case-insensitively.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">A segment has a value but no key, such as <c>"=x"</c>.</exception>
    public static IReadOnlyDictionary<string, string> ParseKeyValuePairs(this string text)
    {
        return text.ParseKeyValuePairs(DefaultPairSeparator, DefaultKeyValueSeparator);
    }

    /// <summary>
    /// Parses <c>key&lt;sep&gt;value</c> pairs separated by <paramref name="pairSeparator"/> into a dictionary
    /// with case-insensitive keys. Keys and values are trimmed, empty segments are skipped, a segment without
    /// <paramref name="keyValueSeparator"/> becomes a key with an empty value, and when a key repeats the last
    /// value wins. Only the first <paramref name="keyValueSeparator"/> of a segment splits it, so values may
    /// contain it.
    /// </summary>
    /// <example><c>"a:1, b:2".ParseKeyValuePairs(',', ':')</c> returns <c>{ a = 1, b = 2 }</c>.</example>
    /// <param name="text">The text to parse.</param>
    /// <param name="pairSeparator">The character between pairs.</param>
    /// <param name="keyValueSeparator">The character between a key and its value.</param>
    /// <returns>The parsed pairs, keyed case-insensitively.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The two separators are the same character.</exception>
    /// <exception cref="FormatException">A segment has a value but no key, such as <c>"=x"</c>.</exception>
    public static IReadOnlyDictionary<string, string> ParseKeyValuePairs(
        this string text,
        char pairSeparator,
        char keyValueSeparator)
    {
        Check.NotNull(text);
        if (pairSeparator == keyValueSeparator)
        {
            throw new ArgumentException(
                "The pair separator and the key/value separator must differ.",
                nameof(keyValueSeparator));
        }

        Dictionary<string, string> pairs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (string segment in text.Split(pairSeparator))
        {
            string trimmed = segment.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            int separatorIndex = trimmed.IndexOf(keyValueSeparator);
            string key = separatorIndex < 0 ? trimmed : trimmed.Substring(0, separatorIndex).TrimEnd();
            string value = separatorIndex < 0 ? string.Empty : trimmed.Substring(separatorIndex + 1).TrimStart();

            if (key.Length == 0)
            {
                throw new FormatException($"The segment '{trimmed}' has no key.");
            }

            pairs[key] = value;
        }

        return pairs;
    }
}
