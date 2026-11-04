using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class ObjectExtensions
{
    private const int MaxComparisonDepth = 16;
    private static JsonSerializerOptions? _cloneOptions;

    /// <summary>
    /// Lists the public properties whose values differ between two objects. One line gives you an audit log entry.
    /// Nested objects are compared property by property and reported with a dotted path (<c>Address.City</c>);
    /// collections are compared item by item; other values use <see cref="object.Equals(object, object)"/>.
    /// </summary>
    /// <example>
    /// <c>before.CompareProperties(after)</c> → <c>[Email: "a@x.com" -> "b@x.com", Address.City: "Amman" -> "Irbid"]</c>
    /// </example>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="before">The object before the change.</param>
    /// <param name="after">The object after the change.</param>
    /// <returns>The changed properties, in declaration order. Empty when nothing changed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="before"/> or <paramref name="after"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">The objects nest deeper than 16 levels (usually a cycle).</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static IReadOnlyList<PropertyChange> CompareProperties<T>(this T before, T after)
    {
        Check.NotNull(before);
        Check.NotNull(after);

        Type type = before.GetType() == after.GetType() ? before.GetType() : typeof(T);
        List<PropertyChange> changes = new List<PropertyChange>();
        CollectChanges(changes, before, after, type, prefix: string.Empty, depth: 0);

        return changes;
    }

    /// <summary>
    /// Creates a deep copy by serializing to JSON and back (System.Text.Json): nested objects and collections
    /// are copied too, so changing the copy never affects the original.
    /// Copies public properties (including ones with a private setter, and get-only collections) and public fields;
    /// works with records. Reference cycles throw <see cref="JsonException"/>.
    /// </summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="source">The object to copy. Its runtime type is preserved.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="JsonException">The object graph contains a cycle.</exception>
    /// <exception cref="NotSupportedException">The type cannot be serialized or created by System.Text.Json.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    public static T DeepClone<T>(this T source)
    {
        Check.NotNull(source);

        Type runtimeType = source.GetType();
        JsonSerializerOptions options = GetCloneOptions();
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(source, runtimeType, options);

        // '!' is safe: the JSON of a non-null object is never the literal null.
        return (T)JsonSerializer.Deserialize(json, runtimeType, options)!;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static void CollectChanges(
        List<PropertyChange> changes,
        object before,
        object after,
        Type type,
        string prefix,
        int depth)
    {
        if (depth > MaxComparisonDepth)
        {
            throw new InvalidOperationException(
                $"The objects nest deeper than {MaxComparisonDepth} levels; they probably contain a cycle.");
        }

        foreach (PropertyInfo property in GetReadableProperties(type, PublicInstance))
        {
            object? oldValue = property.GetValue(before);
            object? newValue = property.GetValue(after);
            string path = $"{prefix}{property.Name}";

            if (oldValue is { } oldObject && newValue is { } newObject && IsNestedObject(oldObject, newObject))
            {
                CollectChanges(changes, oldObject, newObject, oldObject.GetType(), $"{path}.", depth + 1);
            }
            else if (!ValuesEqual(oldValue, newValue, depth))
            {
                changes.Add(new PropertyChange(path, oldValue, newValue));
            }
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Json)]
    private static void IncludeHiddenWritableMembers(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
        {
            return;
        }

        bool canPopulate = typeInfo.Type.GetConstructor(Type.EmptyTypes) is not null;
        foreach (JsonPropertyInfo property in typeInfo.Properties)
        {
            if (property.Set is not null || property.AttributeProvider is not PropertyInfo clrProperty)
            {
                continue;
            }

            if (clrProperty.GetSetMethod(nonPublic: true) is not null)
            {
                property.Set = (target, value) => clrProperty.SetValue(target, value);
            }
            else if (canPopulate && IsPopulatable(clrProperty.PropertyType))
            {
                // Get-only collections and objects are filled in place, the way object initializers fill them.
                property.ObjectCreationHandling = JsonObjectCreationHandling.Populate;
            }
        }
    }

    private static bool IsPopulatable(Type type)
    {
        return !type.IsValueType && type != typeof(string) && !type.IsArray;
    }

    // A benign race: two callers may build the options at once; both results are equivalent.
    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    private static JsonSerializerOptions GetCloneOptions()
    {
        if (_cloneOptions is { } existing)
        {
            return existing;
        }

        DefaultJsonTypeInfoResolver resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(IncludeHiddenWritableMembers);

        _cloneOptions = new JsonSerializerOptions { IncludeFields = true, TypeInfoResolver = resolver };
        return _cloneOptions;
    }

    private static bool IsNestedObject(object oldValue, object newValue)
    {
        Type type = oldValue.GetType();

        return !ReferenceEquals(oldValue, newValue)
            && type == newValue.GetType()
            && type.IsComplex()
            && oldValue is not IEnumerable;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static bool ValuesEqual(object? oldValue, object? newValue, int depth)
    {
        if (Equals(oldValue, newValue))
        {
            return true;
        }

        if (oldValue is IEnumerable oldItems && newValue is IEnumerable newItems && oldValue is not string)
        {
            return SequencesEqual(oldItems, newItems, depth);
        }

        return false;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static bool SequencesEqual(IEnumerable oldItems, IEnumerable newItems, int depth)
    {
        List<object?> oldList = oldItems.Cast<object?>().ToList();
        List<object?> newList = newItems.Cast<object?>().ToList();

        return oldList.Count == newList.Count
            && oldList.Zip(newList, (oldItem, newItem) => ItemsEqual(oldItem, newItem, depth)).All(equal => equal);
    }

    // Items that are objects are compared by their properties, so an equal copy is not reported as a change.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static bool ItemsEqual(object? oldItem, object? newItem, int depth)
    {
        if (oldItem is { } oldObject && newItem is { } newObject && IsNestedObject(oldObject, newObject))
        {
            List<PropertyChange> itemChanges = new List<PropertyChange>();
            CollectChanges(itemChanges, oldObject, newObject, oldObject.GetType(), string.Empty, depth + 1);
            return itemChanges.Count == 0;
        }

        return ValuesEqual(oldItem, newItem, depth + 1);
    }
}
