using System.Collections.Generic;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Specialized;

/// <summary>
/// Extension methods for <see cref="NameValueCollection"/> and key/value pairs.
/// </summary>
public static class NameValueCollectionExtensions
{
    /// <summary>
    /// Builds a URL query string. A key with several values is repeated (<c>a=1&amp;a=2</c>).
    /// Keys and values are percent-encoded (spaces become <c>%20</c>).
    /// </summary>
    /// <param name="collection">The parameters.</param>
    /// <returns>The query string without a leading '?'.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="collection"/> is <c>null</c>.</exception>
    public static string ToQueryString(this NameValueCollection collection)
    {
        Check.NotNull(collection);

        IEnumerable<string> pairs =
            from key in collection.AllKeys
            from value in collection.GetValues(key) ?? new string?[] { null }
            select QueryStringFormatter.Pair(key ?? string.Empty, value);

        return string.Join("&", pairs);
    }

    /// <summary>
    /// Builds a URL query string from key/value pairs, for example a <c>Dictionary&lt;string, string&gt;</c>.
    /// Keys and values are percent-encoded (spaces become <c>%20</c>).
    /// </summary>
    /// <param name="collection">The parameters.</param>
    /// <returns>The query string without a leading '?'.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="collection"/> is <c>null</c>.</exception>
    public static string ToQueryString(this IEnumerable<KeyValuePair<string, string?>> collection)
    {
        Check.NotNull(collection);

        return string.Join("&", collection.Select(pair => QueryStringFormatter.Pair(pair.Key, pair.Value)));
    }
}
