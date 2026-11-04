using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Builds URLs safely: path segments and query values are always percent-encoded, slashes are handled for you.
/// <code>
/// Uri url = apiBase.Append("users", userId, "orders").WithQuery(new { status = "open", page = 2 });
/// // https://api.example.com/users/42/orders?status=open&amp;page=2
/// </code>
/// </summary>
public static class UriExtensions
{
    private const char PathSeparator = '/';
    private const char QueryPrefix = '?';
    private const char QueryParameterSeparator = '&';
    private const char KeyValueSeparator = '=';
    private const char FormEncodedSpace = '+';
    private const string KeyPropertyName = "Key";
    private const string ValuePropertyName = "Value";

    // The name of Append's parameter, reported by the helpers that validate its items.
    private const string SegmentsParameterName = "segments";
    private const string SystemNamespace = "System";
    private const string MicrosoftNamespace = "Microsoft";
    private const char NamespaceSeparator = '.';

    // Framework types that are not IFormattable on every target but whose ToString() is meaningful segment text.
    private static readonly HashSet<Type> FrameworkSegmentTypes = new HashSet<Type>
    {
        typeof(Version),
        typeof(IPAddress),
        typeof(Uri),
    };

    // Types (and their subclasses) whose ToString() is noise or sensitive: an exception's message, a type name,
    // "Value is not created.", "System.Threading.Tasks.Task`1[System.Int32]".
    private static readonly Type[] NoiseBaseTypes =
    {
        typeof(Exception),
        typeof(MemberInfo),
        typeof(Delegate),
        typeof(Task),
        typeof(DictionaryEntry),
    };

    private static readonly Type[] NoiseGenericTypes =
    {
        typeof(KeyValuePair<,>),
        typeof(Memory<>),
        typeof(ReadOnlyMemory<>),
        typeof(Lazy<>),
    };

    /// <summary>
    /// Adds path segments to an absolute URL. Each segment is percent-encoded, so <c>"a/b"</c> stays one segment
    /// (<c>a%2Fb</c>) and user input cannot change the path. Numbers, dates and other <c>IFormattable</c> values
    /// use the invariant culture; a value written through its own <c>ToString()</c> (a type that is not
    /// <c>IFormattable</c>) uses whatever culture that method uses, so keep such a <c>ToString()</c>
    /// culture-independent (a <c>ToString()</c> that formats a decimal with the current culture gives
    /// <c>1%2C5</c> under de-DE and <c>1.5</c> under en-US).
    /// A collection argument (an array or list, but not a string) adds one segment per item, and each item follows
    /// the same rules. An existing query string and fragment are kept.
    /// <para>
    /// Each segment (or collection item) must be a value that formats as meaningful text: a string, number, enum,
    /// <c>bool</c>, <c>char</c>, <c>Guid</c>, date/time value or <c>Uri</c>; any other <c>IFormattable</c> value
    /// (such as <c>BigInteger</c>, written with the invariant culture), including one whose type a source generator
    /// marked <c>[CompilerGenerated]</c>; a <c>Version</c> or <c>IPAddress</c>; or a type of your own (outside the
    /// <c>System</c> and <c>Microsoft</c> namespaces) that declares a hand-written <c>ToString()</c> override (such
    /// as a strongly-typed ID record). Everything else throws, because its <c>ToString()</c> would become a noise
    /// or sensitive segment: an exception, even your own subclass (its message), a <c>Type</c> or other reflection
    /// object, a delegate, a <c>Task</c>, <c>Memory&lt;T&gt;</c>, <c>ReadOnlyMemory&lt;T&gt;</c>,
    /// <c>Lazy&lt;T&gt;</c>, any other framework type that is not <c>IFormattable</c> (such as
    /// <c>StringBuilder</c>), a <c>KeyValuePair</c> or <c>DictionaryEntry</c> (<c>[a, 1]</c>), a tuple, an
    /// anonymous object, a record that keeps the compiler-generated <c>ToString()</c>
    /// (<c>OrderId { Value = 42 }</c>), or a type that inherits <c>ToString()</c> from <c>object</c> (its type
    /// name). This is also why a dictionary argument throws.
    /// </para>
    /// <para>
    /// Calling <c>Append()</c> with no segments at all (an empty <paramref name="segments"/> array) returns
    /// <paramref name="uri"/> unchanged, without adding a trailing slash.
    /// </para>
    /// <para>
    /// Missing values are never skipped: a <c>null</c>, empty or whitespace-only segment throws, because dropping it
    /// would silently change which resource the URL points to (<c>users/{id}/orders</c> would become
    /// <c>users/orders</c>).
    /// </para>
    /// </summary>
    /// <example><c>apiBase.Append("users", new[] { 1, 2 })</c> → <c>.../users/1/2</c></example>
    /// <param name="uri">The absolute base URL.</param>
    /// <param name="segments">The segments to add, or collections of segments.</param>
    /// <returns>The new URL.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="uri"/> or <paramref name="segments"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="uri"/> is not absolute; or a segment (or collection item) is <c>null</c>, empty,
    /// whitespace-only, "." or "..", does not format as meaningful text (see above), or is itself a collection
    /// inside a collection;
    /// or a collection argument is empty.
    /// </exception>
    public static Uri Append(this Uri uri, params object?[] segments)
    {
        UriBuilder builder = CreateBuilder(uri);
        Check.NotNull(segments);
        if (segments.Length == 0)
        {
            return uri;
        }

        List<string> encoded = segments
            .SelectMany(ExpandSegment)
            .Select(EncodeSegment)
            .ToList();

        string basePath = builder.Path.TrimEnd(PathSeparator);
        builder.Path = $"{basePath}{PathSeparator}{string.Join(PathSeparator.ToString(), encoded)}";
        return builder.Uri;
    }

    /// <summary>
    /// Sets query parameters with "with" semantics: a parameter the URL already has with the same name
    /// (case-sensitive) is replaced (all its old values are removed and the new values are added at the end);
    /// unrelated parameters keep their values and order; new names are added at the end.
    /// Keys and values are percent-encoded, with the same formatting rules as <c>ToQueryString()</c>.
    /// <para>
    /// <paramref name="parameters"/> can be:
    /// an object, whose public properties become parameters exactly as <c>object.ToQueryString()</c> writes them
    /// (nested objects become <c>Address.City=...</c>);
    /// any <c>IDictionary</c> (<c>Dictionary&lt;string, string&gt;</c>, <c>Dictionary&lt;string, object?&gt;</c>,
    /// <c>Hashtable</c>, ...);
    /// or any <c>IEnumerable&lt;KeyValuePair&lt;string, TValue&gt;&gt;</c>, where a key may appear more than once.
    /// Dictionary and pair keys and values are formatted alike: numbers, dates and other <c>IFormattable</c> values use
    /// the invariant culture. Values must be simple values or collections of simple values; any other key or value
    /// is written with its <c>ToString()</c>, which may depend on the current culture.
    /// </para>
    /// <para>
    /// <c>null</c> values are skipped, so a <c>null</c> does not remove an existing parameter. A collection value
    /// repeats the key (<c>ids=1&amp;ids=2</c>). To set raw query text, use <c>UriBuilder.Query</c>.
    /// </para>
    /// </summary>
    /// <example>
    /// <c>new Uri("https://x.io/s?page=1&amp;q=a").WithQuery(new { page = 2 })</c> → <c>...?q=a&amp;page=2</c>
    /// </example>
    /// <param name="uri">The absolute URL.</param>
    /// <param name="parameters">An object, an <c>IDictionary</c> or a sequence of key/value pairs.</param>
    /// <returns>The new URL.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="uri"/> or <paramref name="parameters"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="uri"/> is not absolute; or <paramref name="parameters"/> is a string, another simple value
    /// (number, date, Guid, ...) or a collection that is not a dictionary or key/value pairs; or a dictionary value
    /// contains a nested collection.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The object's property graph is deeper than 16 levels (usually a cycle).
    /// </exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static Uri WithQuery(this Uri uri, object parameters)
    {
        UriBuilder builder = CreateBuilder(uri);
        Check.NotNull(parameters);

        List<string> added = FormatQueryParameters(parameters);
        HashSet<string> addedKeys = new HashSet<string>(added.Select(GetDecodedKey), StringComparer.Ordinal);

        IEnumerable<string> kept = builder.Query.TrimStart(QueryPrefix)
            .Split(QueryParameterSeparator)
            .Where(part => part.Length > 0 && !addedKeys.Contains(GetDecodedKey(part)));

        string query = string.Join(QueryParameterSeparator.ToString(), kept.Concat(added));
        builder.Query = query;
        return builder.Uri;
    }

    private static UriBuilder CreateBuilder(Uri uri)
    {
        Check.NotNull(uri);
        if (!uri.IsAbsoluteUri)
        {
            throw new ArgumentException($"'{uri}' is not an absolute URL.", nameof(uri));
        }

        return new UriBuilder(uri);
    }

    private static IEnumerable<object?> ExpandSegment(object? segment)
    {
        if (segment is not IEnumerable items || segment is string)
        {
            return new[] { segment };
        }

        List<object?> expanded = items.Cast<object?>().ToList();
        if (expanded.Count == 0)
        {
            throw new ArgumentException(
                "A collection of path segments cannot be empty; it would silently change the path.",
                SegmentsParameterName);
        }

        return expanded;
    }

    private static string EncodeSegment(object? segment)
    {
        if (segment is IEnumerable and not string)
        {
            throw new ArgumentException(
                "A path segment cannot be a collection inside a collection.",
                SegmentsParameterName);
        }

        if (segment is not null && !FormatsAsSegmentText(segment.GetType()))
        {
            throw new ArgumentException(
                "A path segment must format as meaningful text (text, number, Guid, date, an IFormattable value, "
                + $"or a non-framework type with its own ToString() override); got {segment.GetType()}.",
                SegmentsParameterName);
        }

        string text = QueryStringFormatter.FormatValue(segment);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException(
                "A path segment cannot be null, empty or whitespace; skipping it would change which resource "
                + "the URL points to.",
                SegmentsParameterName);
        }

        // "." and ".." survive percent-encoding unchanged and would make Uri climb out of the base path.
        if (text is "." or "..")
        {
            throw new ArgumentException("A path segment cannot be \".\" or \"..\".", SegmentsParameterName);
        }

        return QueryStringFormatter.Escape(text);
    }

    /// <summary>
    /// <c>true</c> for a simple value, an <c>IFormattable</c> value (checked before <c>[CompilerGenerated]</c>, so a
    /// source-generated ID is accepted), an allow-listed framework type, or a non-framework type with a hand-written
    /// <c>ToString()</c> override; <c>false</c> for noise types (exceptions, reflection objects, delegates, tasks,
    /// memory, lazy values, pairs, tuples), anonymous types, records that keep the compiler-generated
    /// <c>ToString()</c>, and types whose <c>ToString()</c> comes from <c>object</c>, <c>ValueType</c> or another
    /// framework type.
    /// </summary>
    private static bool FormatsAsSegmentText(Type type)
    {
        if (!type.IsComplex())
        {
            return true;
        }

        if (IsNoiseType(type))
        {
            return false;
        }

        if (typeof(IFormattable).IsAssignableFrom(type) || FrameworkSegmentTypes.Contains(type))
        {
            return true;
        }

        // Anonymous types are compiler-generated and have a generated ToString() ("{ Id = 1 }").
        return !type.IsDefined(typeof(CompilerGeneratedAttribute), false) && HasOwnToString(type);
    }

    private static bool IsNoiseType(Type type)
    {
        if (typeof(ITuple).IsAssignableFrom(type) || NoiseBaseTypes.Any(noise => noise.IsAssignableFrom(type)))
        {
            return true;
        }

        for (Type? current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && NoiseGenericTypes.Contains(current.GetGenericTypeDefinition()))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <c>true</c> when the <c>ToString()</c> the type uses is hand-written in a non-framework type: not inherited
    /// from <c>object</c>, <c>ValueType</c> or another framework type, and not generated for a record.
    /// </summary>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2070:Type.GetMethod requires PublicMethods",
        Justification = "object.ToString() is always reachable, so the trimmer keeps every override on an "
            + "instantiated type; a missing override only means the type formats as its name, which is the "
            + "fallback this method reports anyway.")]
    private static bool HasOwnToString(Type type)
    {
        MethodInfo? toString = type.GetMethod(nameof(object.ToString), Type.EmptyTypes);
        return toString?.DeclaringType is not null
            && !IsFrameworkNamespace(toString.DeclaringType.Namespace)
            && !toString.IsDefined(typeof(CompilerGeneratedAttribute), false);
    }

    private static bool IsFrameworkNamespace(string? typeNamespace)
    {
        return typeNamespace is not null
            && (IsNamespaceOrChild(typeNamespace, SystemNamespace)
                || IsNamespaceOrChild(typeNamespace, MicrosoftNamespace));
    }

    private static bool IsNamespaceOrChild(string typeNamespace, string root)
    {
        return typeNamespace == root
            || (typeNamespace.StartsWith(root, StringComparison.Ordinal)
                && typeNamespace.Length > root.Length
                && typeNamespace[root.Length] == NamespaceSeparator);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static List<string> FormatQueryParameters(object parameters)
    {
        IEnumerable<KeyValuePair<string, object?>>? entries = GetKeyValueEntries(parameters);
        if (entries is null)
        {
            // Not a dictionary or pairs: the parameters are the object's properties.
            return parameters.ToQueryString()
                .Split(QueryParameterSeparator)
                .Where(part => part.Length > 0)
                .ToList();
        }

        return entries
            .Where(entry => entry.Value is not null)
            .SelectMany(entry => QueryStringFormatter.Pairs(entry.Key, entry.Value, nameof(parameters)))
            .ToList();
    }

    /// <summary>
    /// Reads an <c>IDictionary</c> or an <c>IEnumerable&lt;KeyValuePair&lt;string, TValue&gt;&gt;</c> as entries;
    /// returns <c>null</c> for an object whose properties are the parameters.
    /// </summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static IEnumerable<KeyValuePair<string, object?>>? GetKeyValueEntries(object parameters)
    {
        if (parameters is IDictionary dictionary)
        {
            return ReadDictionary(dictionary);
        }

        Type? pairType = FindStringKeyPairType(parameters.GetType());
        if (pairType is not null)
        {
            return ReadPairs((IEnumerable)parameters, pairType);
        }

        if (parameters is IEnumerable || !parameters.GetType().IsComplex())
        {
            throw new ArgumentException(
                $"Query parameters must be an object, a dictionary or key/value pairs; got {parameters.GetType()}. "
                + "To set raw query text, use UriBuilder.Query.",
                nameof(parameters));
        }

        return null;
    }

    private static List<KeyValuePair<string, object?>> ReadDictionary(IDictionary dictionary)
    {
        // IDictionary.GetEnumerator yields DictionaryEntry; the plain IEnumerable one may yield KeyValuePair.
        List<KeyValuePair<string, object?>> entries = new List<KeyValuePair<string, object?>>(dictionary.Count);
        IDictionaryEnumerator enumerator = dictionary.GetEnumerator();
        while (enumerator.MoveNext())
        {
            string key = QueryStringFormatter.FormatValue(enumerator.Key);
            entries.Add(new KeyValuePair<string, object?>(key, enumerator.Value));
        }

        return entries;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static IEnumerable<KeyValuePair<string, object?>> ReadPairs(IEnumerable pairs, Type pairType)
    {
        PropertyInfo keyProperty = pairType.GetProperty(KeyPropertyName)
            ?? throw new InvalidOperationException($"{pairType} has no {KeyPropertyName} property.");
        PropertyInfo valueProperty = pairType.GetProperty(ValuePropertyName)
            ?? throw new InvalidOperationException($"{pairType} has no {ValuePropertyName} property.");

        return pairs
            .Cast<object>()
            .Select(pair => new KeyValuePair<string, object?>(
                QueryStringFormatter.FormatValue(keyProperty.GetValue(pair)),
                valueProperty.GetValue(pair)))
            .ToList();
    }

    /// <summary>Finds <c>KeyValuePair&lt;string, TValue&gt;</c> when the type is a sequence of such pairs.</summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static Type? FindStringKeyPairType(Type type)
    {
        return type.GetInterfaces()
            .Where(candidate => candidate.IsGenericType
                && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(sequence => sequence.GetGenericArguments()[0])
            .FirstOrDefault(item => item.IsGenericType
                && item.GetGenericTypeDefinition() == typeof(KeyValuePair<,>)
                && item.GetGenericArguments()[0] == typeof(string));
    }

    /// <summary>
    /// The decoded parameter name of one <c>key=value</c> part; '+' counts as a space, as servers read it.
    /// </summary>
    private static string GetDecodedKey(string part)
    {
        int separatorIndex = part.IndexOf(KeyValueSeparator);
        string key = separatorIndex < 0 ? part : part.Substring(0, separatorIndex);
        return Uri.UnescapeDataString(key.Replace(FormEncodedSpace, ' '));
    }
}
