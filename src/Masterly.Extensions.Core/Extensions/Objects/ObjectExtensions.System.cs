using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// General-purpose extension methods for any object.
/// </summary>
public static partial class ObjectExtensions
{
    private const int MaxQueryStringDepth = 16;
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;

    /// <summary>
    /// Checks whether the object is a <typeparamref name="T"/> (or derives from / implements it).
    /// </summary>
    /// <typeparam name="T">The type to test for.</typeparam>
    /// <param name="obj">The object. <c>null</c> returns <c>false</c>.</param>
    /// <returns><c>true</c> if <paramref name="obj"/> is a <typeparamref name="T"/>.</returns>
    public static bool Is<T>([NotNullWhen(true)] this object? obj)
    {
        return obj is T;
    }

    /// <summary>
    /// Checks whether the object is an instance of <paramref name="type"/> (or derives from / implements it).
    /// Same rule as <see cref="Is{T}(object)"/>.
    /// </summary>
    /// <param name="obj">The object. <c>null</c> returns <c>false</c>.</param>
    /// <param name="type">The type to test for.</param>
    /// <returns><c>true</c> if <paramref name="obj"/> is an instance of <paramref name="type"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool Is([NotNullWhen(true)] this object? obj, Type type)
    {
        Check.NotNull(type);

        return type.IsInstanceOfType(obj);
    }

    /// <summary>
    /// Casts the object to <typeparamref name="T"/>. Reads well in fluent chains.
    /// </summary>
    /// <typeparam name="T">The target type.</typeparam>
    /// <param name="obj">The object.</param>
    /// <returns>The same object, typed as <typeparamref name="T"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidCastException"><paramref name="obj"/> is not a <typeparamref name="T"/>.</exception>
    public static T As<T>(this object obj)
        where T : class
    {
        Check.NotNull(obj);

        return (T)obj;
    }

    /// <summary>
    /// Converts the value to <typeparamref name="T"/> using the invariant culture.
    /// Supports numbers, strings, enums (by name or number), Guid, TimeSpan, DateTimeOffset and other
    /// types with a <see cref="ComponentModel.TypeConverter"/>.
    /// </summary>
    /// <example><c>"42".To&lt;int&gt;()</c>, <c>"Monday".To&lt;DayOfWeek&gt;()</c>, <c>"1".To&lt;DayOfWeek&gt;()</c></example>
    /// <typeparam name="T">The target value type.</typeparam>
    /// <param name="obj">The value.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidCastException">There is no conversion to <typeparamref name="T"/>.</exception>
    /// <exception cref="FormatException">The text is not in a valid format for <typeparamref name="T"/>.</exception>
    public static T To<T>(this object obj)
        where T : struct
    {
        Check.NotNull(obj);

        // '!' is safe: ConvertTo returns null only for a null input, which was rejected above.
        return (T)ValueConverter.ConvertTo(obj, typeof(T))!;
    }

    /// <summary>
    /// Converts the value to <paramref name="type"/> using the invariant culture. See <see cref="To{T}(object)"/>.
    /// </summary>
    /// <param name="obj">The value.</param>
    /// <param name="type">The target type.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> or <paramref name="type"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidCastException">There is no conversion to <paramref name="type"/>.</exception>
    public static object To(this object obj, Type type)
    {
        Check.NotNull(obj);
        Check.NotNull(type);

        // '!' is safe: ConvertTo returns null only for a null input, which was rejected above.
        return ValueConverter.ConvertTo(obj, type)!;
    }

    /// <summary>
    /// Checks whether the item is one of the given values.
    /// </summary>
    /// <example><c>status.IsIn(Status.Active, Status.Pending)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="item">The item. May be <c>null</c>.</param>
    /// <param name="list">The values.</param>
    /// <returns><c>true</c> if the item equals one of the values.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="list"/> is <c>null</c>.</exception>
    public static bool IsIn<T>(this T item, params T[] list)
    {
        Check.NotNull(list);

        return item.IsIn((IEnumerable<T>)list);
    }

    /// <summary>
    /// Checks whether the item is in the sequence.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="item">The item. May be <c>null</c>.</param>
    /// <param name="items">The values.</param>
    /// <returns><c>true</c> if the item equals one of the values.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <c>null</c>.</exception>
    public static bool IsIn<T>(this T item, IEnumerable<T> items)
    {
        Check.NotNull(items);

        return items.Contains(item);
    }

    /// <summary>
    /// Applies <paramref name="func"/> only when <paramref name="condition"/> is <c>true</c>. Useful in fluent chains.
    /// </summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="obj">The object.</param>
    /// <param name="condition">Whether to apply the function.</param>
    /// <param name="func">The function.</param>
    /// <returns>The function's result, or <paramref name="obj"/> when the condition is <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="func"/> is <c>null</c>.</exception>
    public static T If<T>(this T obj, bool condition, Func<T, T> func)
    {
        Check.NotNull(func);

        return condition ? func(obj) : obj;
    }

    /// <summary>
    /// Runs <paramref name="action"/> only when <paramref name="condition"/> is <c>true</c>, then returns the object.
    /// </summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="obj">The object.</param>
    /// <param name="condition">Whether to run the action.</param>
    /// <param name="action">The action.</param>
    /// <returns><paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <c>null</c>.</exception>
    public static T If<T>(this T obj, bool condition, Action<T> action)
    {
        Check.NotNull(action);

        if (condition)
        {
            action(obj);
        }

        return obj;
    }

    /// <summary>
    /// Copies the object's readable, non-indexer properties into a dictionary keyed by property name.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <param name="bindingAttr">Which properties to read.</param>
    /// <returns>The property values.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static IDictionary<string, object?> AsDictionary(this object source, BindingFlags bindingAttr = PublicInstance)
    {
        Check.NotNull(source);

        return GetReadableProperties(source.GetType(), bindingAttr)
            .ToDictionary<PropertyInfo, string, object?>(property => property.Name, property => property.GetValue(source));
    }

    /// <summary>
    /// Builds a URL query string from the object's public properties, in the format ASP.NET Core model binding reads:
    /// nested objects become <c>Address.City=...</c>, collections of values repeat the key (<c>Ids=1&amp;Ids=2</c>)
    /// and collections of objects are indexed (<c>Items[0].Name=...</c>). Null properties are skipped.
    /// Keys are percent-encoded like values, so brackets appear as <c>Items%5B0%5D.Name</c>; ASP.NET Core decodes them.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <param name="collectionSeparator">
    /// <c>null</c> to repeat the key for each collection value; otherwise the values are joined with it (for example ",").
    /// </param>
    /// <returns>The query string without a leading '?'.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">The object graph is deeper than 16 levels (usually a cycle).</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static string ToQueryString(this object source, string? collectionSeparator = null)
    {
        Check.NotNull(source);

        List<string> pairs = new List<string>();
        AppendQueryPairs(pairs, source, prefix: string.Empty, collectionSeparator, depth: 0);
        return string.Join("&", pairs);
    }

    /// <summary>
    /// Trims every public readable and writable string property of the object, in place.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static void TrimStringProperties(this object source)
    {
        Check.NotNull(source);

        IEnumerable<PropertyInfo> stringProperties = GetReadableProperties(source.GetType(), PublicInstance)
            .Where(property => property.PropertyType == typeof(string) && property.CanWrite);

        foreach (PropertyInfo property in stringProperties)
        {
            if (property.GetValue(source) is string value)
            {
                property.SetValue(source, value.Trim());
            }
        }
    }

    /// <summary>
    /// Checks whether the value is a boxed number: any integer or floating-point type, decimal,
    /// <c>Half</c>, <c>Int128</c> or <c>UInt128</c>.
    /// </summary>
    /// <param name="value">The value. <c>null</c> returns <c>false</c>.</param>
    /// <returns><c>true</c> if the value is numeric.</returns>
    public static bool IsNumber([NotNullWhen(true)] this object? value)
    {
        return value is sbyte or byte or short or ushort or int or uint or long or ulong
            or float or double or decimal
            || (value is not null && NewerBclTypes.IsNumber(value.GetType()));
    }

    /// <summary>
    /// Serializes the object to JSON with System.Text.Json.
    /// </summary>
    /// <param name="obj">The object.</param>
    /// <param name="options">Serializer options, or <c>null</c> for the defaults.</param>
    /// <returns>The JSON text.</returns>
    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    public static string ToJsonString(this object? obj, JsonSerializerOptions? options = null)
    {
        return obj is null ? "null" : JsonSerializer.Serialize(obj, obj.GetType(), options);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static IEnumerable<PropertyInfo> GetReadableProperties(Type type, BindingFlags bindingAttr)
    {
        return type.GetProperties(bindingAttr)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static void AppendQueryPairs(
        List<string> pairs,
        object source,
        string prefix,
        string? collectionSeparator,
        int depth)
    {
        if (depth > MaxQueryStringDepth)
        {
            throw new InvalidOperationException(
                $"The object graph is deeper than {MaxQueryStringDepth} levels; it probably contains a cycle.");
        }

        foreach (PropertyInfo property in GetReadableProperties(source.GetType(), PublicInstance))
        {
            object? value = property.GetValue(source);
            if (value is not null)
            {
                AppendQueryValue(pairs, $"{prefix}{property.Name}", value, collectionSeparator, depth);
            }
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static void AppendQueryValue(
        List<string> pairs,
        string key,
        object value,
        string? collectionSeparator,
        int depth)
    {
        if (!value.GetType().IsComplex())
        {
            pairs.Add(QueryStringFormatter.Pair(key, value));
        }
        else if (value is IEnumerable sequence)
        {
            AppendQuerySequence(pairs, key, sequence.OfType<object>().ToList(), collectionSeparator, depth);
        }
        else
        {
            AppendQueryPairs(pairs, source: value, prefix: $"{key}.", collectionSeparator, depth + 1);
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static void AppendQuerySequence(
        List<string> pairs,
        string key,
        List<object> items,
        string? collectionSeparator,
        int depth)
    {
        bool allSimple = items.All(item => !item.GetType().IsComplex());

        if (allSimple && collectionSeparator is not null)
        {
            string joined = string.Join(collectionSeparator, items.Select(QueryStringFormatter.FormatValue));
            pairs.Add($"{QueryStringFormatter.Escape(key)}={QueryStringFormatter.Escape(joined)}");
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            string itemKey = allSimple ? key : $"{key}[{i}]";
            AppendQueryValue(pairs, itemKey, items[i], collectionSeparator, depth + 1);
        }
    }
}
