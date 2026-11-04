using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Copies public properties by name (case-insensitive) from one object to another. Only properties with a public
/// setter are written; an <c>init</c> setter only on an object the mapping itself created. Simple values are
/// converted (string ↔ number, enum, Guid, ...), nested classes are mapped into new instances (a struct of the same
/// type is copied by value, so its reference-type members are shared), collections are mapped item by item into new
/// collections, and dictionaries are copied into a new dictionary of the same type. Each source object or collection
/// is mapped once per target type, so cycles and back-references keep their shape. In skip-nulls (PATCH) mode a
/// PATCH object is merged into the existing nested object, and a complete value is merged only into an existing
/// object of the same runtime type that has public non-init setters (and is not a framework type); otherwise the
/// complete value replaces it. An object of the source graph, or one the same call assigned, is never merged into.
/// An exception thrown by user code (a getter, a constructor, an <c>Add</c> method, the setter of a type that is not
/// a framework type) propagates unchanged.
/// </summary>
internal static class ObjectMapper
{
    private const int MaxDepth = 16;
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;
    private const BindingFlags DeclaredInstanceFields =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private const string IsExternalInitTypeName = "System.Runtime.CompilerServices.IsExternalInit";
    private const string ComparerPropertyName = "Comparer";
    private const string AnonymousTypeMarker = "AnonymousType";
    private const string PublicKeyTokenFormat = "x2";

    // The public key tokens Microsoft signs the .NET runtime, .NET Framework, ASP.NET Core and Microsoft.Extensions
    // assemblies with. A type is a framework type when its assembly carries one of them, whatever its namespace.
    private static readonly HashSet<string> FrameworkPublicKeyTokens = new HashSet<string>(StringComparer.Ordinal)
    {
        "b03f5f7f11d50a3a",
        "b77a5c561934e089",
        "cc7b13ffcd2ddd51",
        "31bf3856ad364e35",
        "7cec85d7bea7798e",
        "adb9793829ddae60",
    };

    // Weak keys, so a cached entry never keeps a collectible assembly alive.
    private static readonly ConditionalWeakTable<Assembly, FrameworkAssemblyFlag> FrameworkAssemblies =
        new ConditionalWeakTable<Assembly, FrameworkAssemblyFlag>();

    /// <summary>Copies <paramref name="source"/> onto <paramref name="target"/>.</summary>
    /// <param name="source">The object to read.</param>
    /// <param name="target">The object to write.</param>
    /// <param name="skipNulls"><c>true</c> for PATCH semantics.</param>
    /// <param name="targetIsNew"><c>true</c> when the caller just created <paramref name="target"/>, which allows
    /// <c>init</c> setters to be written, exactly like an object initializer.</param>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static void Copy(object source, object target, bool skipNulls, bool targetIsNew)
    {
        MappingState state = new MappingState(skipNulls);
        state.Mapped.Add(source, target);
        state.Updating.Add(source, target);
        state.Protect(source);
        CopyProperties(source, target, targetIsNew, state);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static bool IsCollectionType(Type type)
    {
        return type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static void CopyProperties(object source, object target, bool targetIsNew, MappingState state)
    {
        EnsureDepth(state);

        ILookup<string, PropertyInfo> targetProperties = TargetLookup(target.GetType());
        foreach (PropertyInfo sourceProperty in ReadableProperties(source.GetType()))
        {
            PropertyInfo? targetProperty = SelectTarget(targetProperties[sourceProperty.Name], sourceProperty.Name);
            if (targetProperty is null || !IsWritable(targetProperty, allowInit: targetIsNew))
            {
                continue;
            }

            object? value = GetProperty(sourceProperty, source);
            if (value is null && state.SkipNulls)
            {
                continue;
            }

            state.Protect(value);
            if (state.SkipNulls && TryUpdateExisting(value, target, targetProperty, state))
            {
                continue;
            }

            object? mapped = MapValue(value, targetProperty.PropertyType, targetProperty.Name, state);
            SetProperty(targetProperty, target, mapped);
            state.Protect(mapped);
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object? GetProperty(PropertyInfo property, object instance)
    {
        return InvokeUserCode(() => property.GetValue(instance));
    }

    // A setter of a framework type (CultureInfo, IPAddress, ...) that rejects a value surfaces as the documented
    // InvalidOperationException naming the property. An exception thrown by the setter of any other type (a domain
    // rule in the caller's own class) is rethrown unchanged, so the caller can catch its own exception type.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static void SetProperty(PropertyInfo property, object target, object? value)
    {
        try
        {
            property.SetValue(target, value);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            if (IsFrameworkType(property.SetMethod?.DeclaringType ?? target.GetType()))
            {
                throw new InvalidOperationException(
                    $"Cannot map property '{property.Name}': the setter of '{target.GetType()}' rejected the value.",
                    exception.InnerException);
            }

            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    // Reflection wraps an exception thrown by the invoked code (a getter, a constructor, an Add method) in a
    // TargetInvocationException; the original exception is rethrown unchanged, with its stack trace.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static TResult InvokeUserCode<TResult>(Func<TResult> call)
    {
        try
        {
            return call();
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static void EnsureDepth(MappingState state)
    {
        if (state.Depth > MaxDepth)
        {
            throw new InvalidOperationException(
                $"Mapping is nested deeper than {MaxDepth} levels; the objects probably contain a cycle.");
        }
    }

    // PATCH of a nested object the target already holds. A PATCH object is merged into it, so nested fields the
    // source does not carry keep their values; when the existing object cannot be updated in place (only init
    // setters, a framework type) it is left unchanged. A complete value is merged only into an existing object of
    // the same runtime type that can be updated in place. Returns false when the value is mapped as usual instead
    // (no existing object, or a value that replaces it).
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool TryUpdateExisting(object? value, object target, PropertyInfo targetProperty, MappingState state)
    {
        Type propertyType = targetProperty.PropertyType;
        if (value is null
            || !value.GetType().IsComplex()
            || IsCollectionType(propertyType)
            || MapsAsCollection(value, propertyType)
            || targetProperty.GetMethod is not { IsPublic: true })
        {
            return false;
        }

        object? existing = GetProperty(targetProperty, target);
        if (existing is null || !IsPlainObject(existing.GetType()) || IsAnonymousType(existing.GetType()))
        {
            // An anonymous object is a value, not an object to update: whatever the source sends replaces it.
            return false;
        }

        if (ReferenceEquals(existing, value))
        {
            // The target already holds this very object (UpdateFrom(itself), or an object both graphs share).
            return true;
        }

        bool canUpdateInPlace = CanUpdateInPlace(existing.GetType());
        bool isPatchObject = IsPatchObject(value, propertyType);
        if (state.IsProtected(existing))
        {
            // An object of the source graph, or one this call assigned (a reference shared with the source, a copy,
            // the root through a back-reference), is never merged into, so the caller's source objects are never
            // changed: the value replaces it. A PATCH object still leaves an object it may not write unchanged.
            return isPatchObject && !canUpdateInPlace;
        }

        if (!isPatchObject && (!canUpdateInPlace || value.GetType() != existing.GetType()))
        {
            // A complete value replaces an immutable value (a record, a struct without setters, JsonElement,
            // Version, a framework object) and an object of another runtime type (a Cat where a Dog is held).
            return false;
        }

        if (!canUpdateInPlace || !state.Updating.Add(value, existing))
        {
            // A PATCH object cannot change an object UpdateFrom may not write, and a pair already being updated (a
            // cycle in both graphs) is not updated again: the existing object stays as it is.
            return true;
        }

        CopyProperties(value, existing, targetIsNew: false, state.Deeper());
        if (existing.GetType().IsValueType)
        {
            // A struct was read as a boxed copy; write the updated copy back.
            SetProperty(targetProperty, target, existing);
        }

        return true;
    }

    // A PATCH object carries some fields of the property's object: an anonymous object (also for an 'object' or
    // base-typed property) or a value that is not an instance of the property type (a PATCH DTO). Any other value
    // is a complete value of the property type.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsPatchObject(object value, Type propertyType)
    {
        return IsAnonymousType(value.GetType()) || !propertyType.IsInstanceOfType(value);
    }

    // The existing object is updated in place only through public non-init setters, and never when it is a
    // framework type (CultureInfo, IPAddress, ...), whose setters change shared or validated state.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool CanUpdateInPlace(Type existingType)
    {
        return !IsFrameworkType(existingType) && HasWritableProperties(existingType, allowInit: false);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsAnonymousType(Type type)
    {
        return type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)
            && type.Name.Contains(AnonymousTypeMarker, StringComparison.Ordinal);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object? MapValue(object? value, Type targetType, string propertyName, MappingState state)
    {
        if (value is null)
        {
            return MapNull(targetType, propertyName);
        }

        if (!value.GetType().IsComplex())
        {
            return targetType.IsInstanceOfType(value) ? value : ConvertSimple(value, targetType, propertyName);
        }

        if (!targetType.IsComplex())
        {
            return ConvertComplexToSimple(value, targetType, propertyName);
        }

        if (MapsAsCollection(value, targetType))
        {
            return MapEnumerable((IEnumerable)value, targetType, propertyName, state);
        }

        if (IsCollectionType(targetType))
        {
            throw new InvalidCastException(
                $"Cannot map property '{propertyName}': a '{value.GetType()}' is not a collection, so it cannot be "
                + $"mapped to '{targetType}'.");
        }

        return MapObject(value, targetType, propertyName, state);
    }

    // A collection is mapped as a collection only into a collection property, or into 'object' (which says nothing,
    // so the value's own type decides). Into any other property type it is mapped as an object, by its properties.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool MapsAsCollection(object value, Type targetType)
    {
        return value is IEnumerable && (IsCollectionType(targetType) || targetType == typeof(object));
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object? MapNull(Type targetType, string propertyName)
    {
        if (targetType.IsValueType && Nullable.GetUnderlyingType(targetType) is null)
        {
            throw new InvalidCastException(
                $"Cannot map property '{propertyName}': null cannot be assigned to the non-nullable type "
                + $"'{targetType}'.");
        }

        return null;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object? ConvertSimple(object value, Type targetType, string propertyName)
    {
        try
        {
            return ValueConverter.ConvertTo(value, targetType);
        }
        catch (Exception exception) when (
            exception is InvalidCastException or FormatException or OverflowException or ArgumentException)
        {
            throw new InvalidCastException(
                $"Cannot map property '{propertyName}': '{value}' does not convert to '{targetType}'.",
                exception);
        }
    }

    // A collection or object only becomes a simple value through a real conversion (IConvertible or a dedicated
    // TypeConverter) — never through ToString(), which would write "(Collection)" or a type name.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object? ConvertComplexToSimple(object value, Type targetType, string propertyName)
    {
        if (value is not IEnumerable && HasDedicatedConversion(value.GetType(), targetType))
        {
            return ConvertSimple(value, targetType, propertyName);
        }

        throw new InvalidCastException(
            $"Cannot map property '{propertyName}': a '{value.GetType()}' is not a simple value, so it does not "
            + $"convert to '{targetType}'.");
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool HasDedicatedConversion(Type valueType, Type targetType)
    {
        Type underlyingTarget = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return typeof(IConvertible).IsAssignableFrom(valueType)
            || TypeDescriptor.GetConverter(underlyingTarget).CanConvertFrom(valueType)
            || TypeDescriptor.GetConverter(valueType).GetType() != typeof(TypeConverter);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object MapObject(object value, Type targetType, string propertyName, MappingState state)
    {
        Type valueType = value.GetType();
        bool fitsAsIs = targetType.IsInstanceOfType(value);
        if (fitsAsIs && !CanCopyThroughSetters(valueType))
        {
            // A copy through setters would lose state: share the reference instead.
            return value;
        }

        // Same (or derived) type: copy into a new instance of the value's own type so the result does not share
        // state with the source.
        Type createType = fitsAsIs ? valueType : Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (state.Mapped.TryGet(value, createType, out object? counterpart))
        {
            // The source object was mapped before (a cycle or back-reference): reuse its copy.
            return counterpart;
        }

        if (!CanCreate(createType))
        {
            throw new InvalidOperationException(
                $"Cannot map property '{propertyName}': '{targetType}' has no parameterless constructor.");
        }

        // A copy of the same type is a clone, so it also copies null values.
        return CreateAndCopy(value, createType, fitsAsIs ? state.DeeperCopyingNulls() : state.Deeper());
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object CreateAndCopy(object source, Type targetType, MappingState state)
    {
        // For a struct this is a boxed default value; Copy writes into the box, which is then assigned.
        object target = CreateInstance(targetType);
        state.Mapped.Add(source, target);
        CopyProperties(source, target, targetIsNew: true, state);
        return target;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object MapEnumerable(IEnumerable items, Type targetType, string propertyName, MappingState state)
    {
        bool fitsAsIs = targetType.IsInstanceOfType(items);

        // An 'object' or non-generic target says nothing about the items, so the copy keeps the source's own type.
        Type collectionType = fitsAsIs && !IsDictionaryType(targetType) && !TryGetElementType(targetType, out _)
            ? items.GetType()
            : targetType;

        if (fitsAsIs && collectionType == items.GetType() && HasOwnState(collectionType))
        {
            // A collection class with state of its own (class Team : List<string> { Name }, a private field) would
            // lose it when rebuilt item by item: share the reference instead.
            return items;
        }

        if (IsDictionaryType(collectionType))
        {
            return CopyDictionary(items, targetType, fitsAsIs, propertyName, state);
        }

        if (TryGetElementType(collectionType, out Type elementType))
        {
            return MapCollection(items, collectionType, elementType, propertyName, state);
        }

        if (fitsAsIs)
        {
            // A collection type that cannot be rebuilt (no element type or no parameterless constructor).
            return items;
        }

        throw new InvalidOperationException(
            $"Cannot map property '{propertyName}': '{targetType}' is not a supported collection type.");
    }

    // The copy is registered before its items are mapped, so a collection referenced twice maps to one copy and a
    // collection that contains itself (directly or through its items) reuses the copy instead of recursing.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object MapCollection(
        IEnumerable items, Type collectionType, Type elementType, string propertyName, MappingState state)
    {
        EnsureDepth(state);

        Type copyType = collectionType.IsArray ? collectionType : ConcreteCollectionType(collectionType, elementType);
        if (state.Mapped.TryGet(items, copyType, out object? counterpart))
        {
            return counterpart;
        }

        return collectionType.IsArray
            ? MapArray(items, elementType, propertyName, state)
            : MapIntoNewCollection(items, copyType, elementType, propertyName, state);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static Array MapArray(IEnumerable items, Type elementType, string propertyName, MappingState state)
    {
        List<object?> sourceItems = items.Cast<object?>().ToList();
        Array array = Array.CreateInstance(elementType, sourceItems.Count);
        state.Mapped.Add(items, array);
        for (int index = 0; index < sourceItems.Count; index++)
        {
            array.SetValue(MapItem(sourceItems[index], elementType, propertyName, state), index);
        }

        return array;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object MapIntoNewCollection(
        IEnumerable items, Type concreteType, Type elementType, string propertyName, MappingState state)
    {
        object collection = CreateInstance(concreteType);
        state.Mapped.Add(items, collection);

        // '!' is safe: ICollection<T> always declares Add(T).
        MethodInfo add = typeof(ICollection<>).MakeGenericType(elementType)
            .GetMethod(nameof(ICollection<object>.Add))!;
        foreach (object? item in items)
        {
            object?[] arguments = { MapItem(item, elementType, propertyName, state) };
            InvokeUserCode(() => add.Invoke(collection, arguments));
        }

        return collection;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object CreateInstance(Type type)
    {
        return InvokeUserCode(() => Activator.CreateInstance(type))
            ?? throw new InvalidOperationException($"Cannot create an instance of '{type}'.");
    }

    // The items of a flat collection stay at its depth (only nested objects count towards the depth guard), but a
    // collection nested directly in a collection is one level deeper.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object? MapItem(object? item, Type elementType, string propertyName, MappingState state)
    {
        state.Protect(item);
        bool isNestedCollection = item is not null
            && item.GetType().IsComplex()
            && MapsAsCollection(item, elementType);
        return MapValue(item, elementType, propertyName, isNestedCollection ? state.Deeper() : state);
    }

    // True when a type derives from a framework collection (List<T>, Collection<T>, HashSet<T>, ...) and adds state of
    // its own: an instance field declared by a non-framework type (private, readonly or a backing field) or a public
    // settable property declared by one (List<T>.Capacity and List<T>'s own fields are the framework's). A class that
    // implements ICollection<T> itself keeps its items in a field of its own, so it is rebuilt item by item instead:
    // the copy never shares the source's mutable collection.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool HasOwnState(Type type)
    {
        return DerivesFromFrameworkCollection(type)
            && (InstanceFields(type).Any(field => !IsFrameworkType(field.DeclaringType))
                || MappableProperties(type).Any(property =>
                    IsWritable(property, allowInit: true) && !IsFrameworkType(property.DeclaringType)));
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool DerivesFromFrameworkCollection(Type type)
    {
        for (Type? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (IsCollectionType(current) && IsFrameworkType(current))
            {
                return true;
            }
        }

        return false;
    }

    // Decided by the assembly, not the namespace: the caller's own types in a System.* or Microsoft.* namespace are
    // not framework types.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsFrameworkType(Type? type)
    {
        return type is not null
            && FrameworkAssemblies.GetValue(type.Assembly, FrameworkAssemblyFlag.For).IsFramework;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static Type ConcreteCollectionType(Type collectionType, Type elementType)
    {
        if (!collectionType.IsInterface && !collectionType.IsAbstract)
        {
            return collectionType;
        }

        Type listType = typeof(List<>).MakeGenericType(elementType);
        return collectionType.IsAssignableFrom(listType) ? listType : typeof(HashSet<>).MakeGenericType(elementType);
    }

    // Supported collection targets: one-dimensional arrays, interfaces a List<T> or HashSet<T> can stand in for
    // (IEnumerable<T>, IList<T>, IReadOnlyList<T>, ISet<T>, ...), and concrete types with a public parameterless
    // constructor that implement ICollection<T> (List<T>, HashSet<T>, Collection<T>, LinkedList<T>, ...).
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool TryGetElementType(Type type, out Type elementType)
    {
        elementType = typeof(object);
        if (type.IsArray)
        {
            if (type.GetArrayRank() != 1 || type.GetElementType() is not { } arrayElementType)
            {
                return false;
            }

            elementType = arrayElementType;
            return true;
        }

        if (type.IsInterface || type.IsAbstract)
        {
            if (!type.IsGenericType || type.GetGenericArguments().Length != 1)
            {
                return false;
            }

            Type candidate = type.GetGenericArguments()[0];
            elementType = candidate;
            return type.IsAssignableFrom(typeof(List<>).MakeGenericType(candidate))
                || type.IsAssignableFrom(typeof(HashSet<>).MakeGenericType(candidate));
        }

        if (type.GetConstructor(Type.EmptyTypes) is null)
        {
            return false;
        }

        Type[] collectionInterfaces = GenericInterfaces(type, typeof(ICollection<>)).ToArray();
        if (collectionInterfaces.Length != 1)
        {
            return false;
        }

        elementType = collectionInterfaces[0].GetGenericArguments()[0];
        return true;
    }

    // Only a dictionary that implements the non-generic IDictionary is copied (its values by reference). A
    // dictionary that only implements IDictionary<,> (JsonObject, ExpandoObject) is assigned by reference.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static object CopyDictionary(
        IEnumerable items, Type targetType, bool fitsAsIs, string propertyName, MappingState state)
    {
        if (!fitsAsIs)
        {
            throw new InvalidOperationException(
                $"Cannot map property '{propertyName}': a dictionary is only copied to a property of the same "
                + $"dictionary type, and '{items.GetType()}' does not fit '{targetType}'.");
        }

        if (items is not IDictionary source)
        {
            return items;
        }

        if (state.Mapped.TryGet(source, source.GetType(), out object? counterpart))
        {
            // The same dictionary was copied before: reuse that copy.
            return counterpart;
        }

        IDictionary? copy = CreateEmptyDictionary(source);
        if (copy is null || copy.IsReadOnly)
        {
            // The dictionary type cannot be created (for example an immutable dictionary): keep the reference.
            return items;
        }

        state.Mapped.Add(source, copy);
        IDictionaryEnumerator entries = source.GetEnumerator();
        while (entries.MoveNext())
        {
            copy.Add(entries.Key, entries.Value);
        }

        return copy;
    }

    // Creates an empty dictionary of the same type, keeping its key comparer when the type exposes one.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IDictionary? CreateEmptyDictionary(IDictionary source)
    {
        Type type = source.GetType();
        PropertyInfo? comparer = MappableProperties(type)
            .FirstOrDefault(property => property.Name == ComparerPropertyName);
        if (comparer is not null && type.GetConstructor(new[] { comparer.PropertyType }) is { } comparerConstructor)
        {
            object?[] arguments = { GetProperty(comparer, source) };
            return InvokeUserCode(() => comparerConstructor.Invoke(arguments)) as IDictionary;
        }

        return type.GetConstructor(Type.EmptyTypes) is null ? null : CreateInstance(type) as IDictionary;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsDictionaryType(Type type)
    {
        return typeof(IDictionary).IsAssignableFrom(type)
            || GenericInterfaces(type, typeof(IDictionary<,>)).Any()
            || GenericInterfaces(type, typeof(IReadOnlyDictionary<,>)).Any();
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IEnumerable<Type> GenericInterfaces(Type type, Type genericDefinition)
    {
        IEnumerable<Type> candidates = type.IsInterface ? type.GetInterfaces().Append(type) : type.GetInterfaces();
        return candidates.Where(candidate =>
            candidate.IsGenericType && candidate.GetGenericTypeDefinition() == genericDefinition);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsPlainObject(Type type)
    {
        return type.IsComplex() && !IsCollectionType(type);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool CanCreate(Type type)
    {
        return type.IsValueType
            || (!type.IsAbstract && !type.IsInterface && type.GetConstructor(Type.EmptyTypes) is not null);
    }

    // A class is copied into a new instance through its setters only when every instance field in its hierarchy is
    // the backing field of an auto-property the copy reads and writes (public getter, public or init setter). Any
    // other field (private state, a readonly field, an event) would be lost, so the reference is assigned instead.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool CanCopyThroughSetters(Type type)
    {
        if (type.IsValueType || !CanCreate(type) || !HasWritableProperties(type, allowInit: true))
        {
            return false;
        }

        ILookup<string, PropertyInfo> targets = TargetLookup(type);
        PropertyInfo[] copied = ReadableProperties(type)
            .Select(property => SelectTarget(targets[property.Name], property.Name))
            .OfType<PropertyInfo>()
            .Where(property => IsWritable(property, allowInit: true))
            .ToArray();

        return InstanceFields(type).All(field => copied.Any(property => IsBackingField(field, property)));
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsBackingField(FieldInfo field, PropertyInfo property)
    {
        return field.DeclaringType == property.DeclaringType
            && string.Equals(field.Name, $"<{property.Name}>k__BackingField", StringComparison.Ordinal);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IEnumerable<FieldInfo> InstanceFields(Type type)
    {
        for (Type? current = type; current is not null; current = current.BaseType)
        {
            foreach (FieldInfo field in current.GetFields(DeclaredInstanceFields))
            {
                yield return field;
            }
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool HasWritableProperties(Type type, bool allowInit)
    {
        return MappableProperties(type).Any(property => IsWritable(property, allowInit));
    }

    // Private, protected and internal setters are never written. An init setter is written only on an object the
    // mapping itself created, exactly like an object initializer.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsWritable(PropertyInfo property, bool allowInit)
    {
        return property.SetMethod is { IsPublic: true } setter
            && (allowInit || !setter.ReturnParameter.GetRequiredCustomModifiers()
                .Any(modifier => modifier.FullName == IsExternalInitTypeName));
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static ILookup<string, PropertyInfo> TargetLookup(Type type)
    {
        return MappableProperties(type).ToLookup(property => property.Name, StringComparer.OrdinalIgnoreCase);
    }

    // Among properties whose names differ only in case, or that hide a base property with 'new', prefer the
    // exact-case match, then the one declared by the most-derived type.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static PropertyInfo? SelectTarget(IEnumerable<PropertyInfo> candidates, string sourceName)
    {
        return candidates
            .OrderBy(property => string.Equals(property.Name, sourceName, StringComparison.Ordinal) ? 0 : 1)
            .ThenByDescending(property => InheritanceDepth(property.DeclaringType))
            .FirstOrDefault();
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static int InheritanceDepth(Type? type)
    {
        int depth = 0;
        for (Type? current = type?.BaseType; current is not null; current = current.BaseType)
        {
            depth++;
        }

        return depth;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IEnumerable<PropertyInfo> MappableProperties(Type type)
    {
        return type.GetProperties(PublicInstance).Where(property => property.GetIndexParameters().Length == 0);
    }

    // Public getters only; a property hidden with 'new' is read from the most-derived declaration.
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IEnumerable<PropertyInfo> ReadableProperties(Type type)
    {
        return MappableProperties(type)
            .Where(property => property.GetMethod is { IsPublic: true })
            .GroupBy(property => property.Name, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(property => InheritanceDepth(property.DeclaringType)).First());
    }

    /// <summary>Whether an assembly is signed with one of Microsoft's framework keys; cached per assembly.</summary>
    private sealed class FrameworkAssemblyFlag
    {
        private static readonly FrameworkAssemblyFlag Framework = new FrameworkAssemblyFlag(isFramework: true);
        private static readonly FrameworkAssemblyFlag NotFramework = new FrameworkAssemblyFlag(isFramework: false);

        private FrameworkAssemblyFlag(bool isFramework)
        {
            IsFramework = isFramework;
        }

        public bool IsFramework { get; }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public static FrameworkAssemblyFlag For(Assembly assembly)
        {
            byte[]? token = assembly.GetName().GetPublicKeyToken();
            if (token is null || token.Length == 0)
            {
                return NotFramework;
            }

            string hexToken = string.Concat(
                token.Select(part => part.ToString(PublicKeyTokenFormat, CultureInfo.InvariantCulture)));
            return FrameworkPublicKeyTokens.Contains(hexToken) ? Framework : NotFramework;
        }
    }

    /// <summary>
    /// The objects one PATCH call must never merge into, compared by reference: every object of the source graph
    /// the call reads, and every value it assigns (a reference shared with the source, a copy, the root reached
    /// through a back-reference). For a struct, the box and the reference-type objects the struct holds are recorded.
    /// </summary>
    private sealed class ProtectedObjects
    {
        private readonly HashSet<object> _objects = new HashSet<object>(ReferenceComparer.Instance);

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public void Add(object? value)
        {
            Add(value, depth: 0);
        }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public bool Contains(object value)
        {
            return _objects.Contains(value);
        }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        private void Add(object? value, int depth)
        {
            if (value is null || depth > MaxDepth || !value.GetType().IsComplex())
            {
                return;
            }

            // A boxed struct has an identity too: a property typed 'object' stores the box itself.
            _objects.Add(value);
            if (!value.GetType().IsValueType)
            {
                return;
            }

            // A struct is copied by value, so the objects it references are shared: read its fields (no user code
            // runs) and record them.
            foreach (FieldInfo field in InstanceFields(value.GetType()))
            {
                Add(field.GetValue(value), depth + 1);
            }
        }
    }

    /// <summary>
    /// The depth, null handling, source-to-copy map, in-place update pairs and protected objects of one mapping call.
    /// </summary>
    private sealed class MappingState
    {
        // Only a PATCH call merges into existing objects, so only a PATCH call records the objects it must not
        // merge into.
        private readonly ProtectedObjects? _protectedObjects;

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public MappingState(bool skipNulls)
            : this(skipNulls, 0, new MappedObjects(), new ObjectPairs(), skipNulls ? new ProtectedObjects() : null)
        {
        }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        private MappingState(
            bool skipNulls, int depth, MappedObjects mapped, ObjectPairs updating, ProtectedObjects? protectedObjects)
        {
            SkipNulls = skipNulls;
            Depth = depth;
            Mapped = mapped;
            Updating = updating;
            _protectedObjects = protectedObjects;
        }

        public bool SkipNulls { get; }

        public int Depth { get; }

        /// <summary>The copies the mapping created, reused when a source object is reached again.</summary>
        public MappedObjects Mapped { get; }

        /// <summary>
        /// The (PATCH value, existing object) pairs updated in place. Kept apart from <see cref="Mapped"/> so an
        /// existing target object is never handed out as the copy of a PATCH value; used only to stop cycles.
        /// </summary>
        public ObjectPairs Updating { get; }

        /// <summary>Records an object (or the objects a struct holds) that this call must never merge into.</summary>
        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public void Protect(object? value)
        {
            _protectedObjects?.Add(value);
        }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public bool IsProtected(object value)
        {
            return _protectedObjects is not null && _protectedObjects.Contains(value);
        }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public MappingState Deeper()
        {
            return new MappingState(SkipNulls, Depth + 1, Mapped, Updating, _protectedObjects);
        }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public MappingState DeeperCopyingNulls()
        {
            return new MappingState(skipNulls: false, Depth + 1, Mapped, Updating, _protectedObjects);
        }
    }

    /// <summary>A set of (source, target) pairs compared by reference.</summary>
    private sealed class ObjectPairs
    {
        private readonly Dictionary<object, HashSet<object>> _targetsBySource =
            new Dictionary<object, HashSet<object>>(ReferenceComparer.Instance);

        /// <summary>Adds the pair; returns <c>false</c> when it was already present.</summary>
        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public bool Add(object source, object target)
        {
            if (!_targetsBySource.TryGetValue(source, out HashSet<object>? targets))
            {
                targets = new HashSet<object>(ReferenceComparer.Instance);
                _targetsBySource.Add(source, targets);
            }

            return targets.Add(target);
        }
    }

    /// <summary>
    /// Remembers, by reference, which object each source object was mapped to, so a source object reached again
    /// (a cycle or a back-reference) reuses its copy. Value types are not tracked: they have no identity.
    /// </summary>
    private sealed class MappedObjects
    {
        private readonly Dictionary<object, List<object>> _bySource =
            new Dictionary<object, List<object>>(ReferenceComparer.Instance);

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public void Add(object source, object mapped)
        {
            if (source.GetType().IsValueType || mapped.GetType().IsValueType)
            {
                return;
            }

            if (!_bySource.TryGetValue(source, out List<object>? targets))
            {
                targets = new List<object>();
                _bySource.Add(source, targets);
            }

            targets.Add(mapped);
        }

        [RequiresUnreferencedCode(TrimWarnings.Reflection)]
        [RequiresDynamicCode(TrimWarnings.Reflection)]
        public bool TryGet(object source, Type mappedType, [NotNullWhen(true)] out object? mapped)
        {
            mapped = _bySource.TryGetValue(source, out List<object>? targets)
                ? targets.FirstOrDefault(target => target.GetType() == mappedType)
                : null;
            return mapped is not null;
        }
    }

    /// <summary>Compares objects by reference, whatever their Equals override says.</summary>
    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new ReferenceComparer();

        bool IEqualityComparer<object>.Equals(object? x, object? y)
        {
            return ReferenceEquals(x, y);
        }

        int IEqualityComparer<object>.GetHashCode(object obj)
        {
            return RuntimeHelpers.GetHashCode(obj);
        }
    }
}
