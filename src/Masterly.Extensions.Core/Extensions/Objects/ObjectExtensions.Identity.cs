using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class ObjectExtensions
{
    private const char PathSeparator = '.';
    private static readonly JsonSerializerOptions CanonicalJsonOptions =
        new JsonSerializerOptions(JsonSerializerDefaults.General) { IncludeFields = false, WriteIndented = false };

    /// <summary>
    /// Serializes the object to canonical JSON: property names sorted ordinally at every depth, no whitespace,
    /// invariant formatting, public properties only. Two objects with the same data produce the same text
    /// whatever the order their properties are declared in, so the result can be compared, hashed or signed.
    /// Arrays keep their order.
    /// </summary>
    /// <example>
    /// <c>new { Zip = "11183", City = "Amman" }.ToCanonicalJson()</c> → <c>{"City":"Amman","Zip":"11183"}</c>
    /// </example>
    /// <param name="obj">The object. <c>null</c> gives <c>"null"</c>.</param>
    /// <returns>The canonical JSON text.</returns>
    /// <exception cref="JsonException">The object graph contains a cycle.</exception>
    /// <exception cref="NotSupportedException">The type cannot be serialized by System.Text.Json.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    public static string ToCanonicalJson(this object? obj)
    {
        if (obj is null)
        {
            return "null";
        }

        JsonNode? node = JsonSerializer.SerializeToNode(obj, obj.GetType(), CanonicalJsonOptions);
        return Canonicalize(node)?.ToJsonString(CanonicalJsonOptions) ?? "null";
    }

    /// <summary>
    /// Fingerprints the object's content: the lower-case hex SHA-256 of its UTF-8 <see cref="ToCanonicalJson"/>.
    /// Two objects with the same public property names and values hash the same, whatever their runtime type,
    /// property order or dictionary implementation — a stable ETag, cache key or change detector for any object
    /// graph. It is content-based, not bound to the type: a <c>Customer</c> and an anonymous object with the
    /// same data share a hash.
    /// </summary>
    /// <example>
    /// <code>
    /// string etag = order.ContentHash();            // "9f86d081884c7d65..." (64 hex characters)
    /// if (etag != request.IfNoneMatch) { ... }       // changed since the client last saw it
    /// </code>
    /// </example>
    /// <param name="obj">The object. <c>null</c> hashes the literal <c>null</c>.</param>
    /// <returns>64 lower-case hex characters.</returns>
    /// <exception cref="JsonException">The object graph contains a cycle.</exception>
    /// <exception cref="NotSupportedException">The type cannot be serialized by System.Text.Json.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    public static string ContentHash(this object? obj)
    {
        return obj.ToCanonicalJson().ToSha256().ToLowerInvariant();
    }

    /// <summary>
    /// Replays property changes onto another object: sets each change's <see cref="PropertyChange.NewValue"/>
    /// on <paramref name="target"/>, following dotted paths (<c>Address.City</c> sets <c>target.Address.City</c>)
    /// and converting the value to the property's type when needed. Together with
    /// <see cref="CompareProperties{T}"/> this is a patch: <c>before.CompareProperties(after).ApplyTo(other)</c>
    /// copies exactly what changed. A collection change sets the whole collection (the value itself, not a copy).
    /// </summary>
    /// <example>
    /// <code>
    /// IReadOnlyList&lt;PropertyChange&gt; patch = original.CompareProperties(edited);
    /// patch.ApplyTo(entity);   // entity now matches `edited` in exactly those properties
    /// </code>
    /// </example>
    /// <param name="changes">The changes to apply, in order.</param>
    /// <param name="target">The object to change.</param>
    /// <exception cref="ArgumentNullException"><paramref name="changes"/> or <paramref name="target"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">A change is <c>null</c>, or a path names a property that does not
    /// exist, is read-only, or sits under an intermediate object that is <c>null</c>. The message names the path.</exception>
    /// <exception cref="InvalidCastException">A value cannot be converted to its property's type.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static void ApplyTo(this IEnumerable<PropertyChange> changes, object target)
    {
        Check.NotNull(changes);
        Check.NotNull(target);

        foreach (PropertyChange change in changes)
        {
            if (change is null)
            {
                throw new ArgumentException("The changes contain a null entry.", nameof(changes));
            }

            SetByPath(target, change.PropertyName, change.NewValue);
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static void SetByPath(object target, string path, object? value)
    {
        string[] segments = path.Split(PathSeparator);
        if (segments.Any(string.IsNullOrEmpty))
        {
            throw new ArgumentException($"The property path '{path}' is not valid.", nameof(path));
        }

        object current = target;
        for (int i = 0; i < segments.Length - 1; i++)
        {
            PropertyInfo property = FindProperty(current, segments[i], path);
            current = property.GetValue(current)
                ?? throw new ArgumentException(
                    $"Cannot apply '{path}': '{string.Join(".", segments.Take(i + 1))}' is null.",
                    nameof(path));
        }

        PropertyInfo leaf = FindProperty(current, segments[segments.Length - 1], path);
        if (!leaf.CanWrite)
        {
            throw new ArgumentException(
                $"Cannot apply '{path}': property '{leaf.Name}' of type '{current.GetType()}' is read-only.",
                nameof(path));
        }

        leaf.SetValue(current, ValueConverter.ConvertTo(value, leaf.PropertyType));
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static PropertyInfo FindProperty(object target, string propertyName, string path)
    {
        return target.GetType().GetProperty(propertyName, PublicInstance)
            ?? throw new ArgumentException(
                $"Cannot apply '{path}': type '{target.GetType()}' has no public property named '{propertyName}'.",
                nameof(path));
    }

    // Objects are rebuilt with their properties in ordinal order; arrays keep their order; values are copied.
    private static JsonNode? Canonicalize(JsonNode? node)
    {
        switch (node)
        {
            case null:
                return null;

            case JsonObject jsonObject:
                JsonObject sorted = new JsonObject();
                foreach (KeyValuePair<string, JsonNode?> property in jsonObject.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    sorted.Add(property.Key, Canonicalize(property.Value));
                }

                return sorted;

            case JsonArray jsonArray:
                JsonArray array = new JsonArray();
                foreach (JsonNode? item in jsonArray)
                {
                    array.Add(Canonicalize(item));
                }

                return array;

            default:
                return node.DeepClone();
        }
    }
}
