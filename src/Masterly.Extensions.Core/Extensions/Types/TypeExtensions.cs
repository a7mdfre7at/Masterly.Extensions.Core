using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for <see cref="Type"/>.
/// </summary>
public static partial class TypeExtensions
{
    private static readonly HashSet<Type> SimpleTypes = new HashSet<Type>
    {
        typeof(string),
        typeof(decimal),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(TimeSpan),
        typeof(Guid),
        typeof(Uri),
    };

    /// <summary>
    /// Gets every interface the type implements plus its abstract base classes.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The interfaces and abstract base classes. Empty for interfaces and <see cref="object"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static Type[] GetInterfacesAndAbstractClasses(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type type)
    {
        Check.NotNull(type);

        if (type.BaseType is null)
        {
            return Array.Empty<Type>();
        }

        List<Type> baseTypes = new List<Type>(type.GetInterfaces());
        for (Type? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsAbstract)
            {
                baseTypes.Add(current);
            }
        }

        return baseTypes.ToArray();
    }

    /// <summary>
    /// Checks whether the type is, inherits from, or implements an open generic type such as <c>IRepository&lt;&gt;</c>.
    /// </summary>
    /// <example><c>typeof(List&lt;int&gt;).IsAssignableToGenericType(typeof(IEnumerable&lt;&gt;))</c> is <c>true</c>.</example>
    /// <param name="givenType">The type to check. <c>null</c> returns <c>false</c>.</param>
    /// <param name="genericType">The open generic type. <c>null</c> returns <c>false</c>.</param>
    /// <returns><c>true</c> if the type matches the generic definition anywhere in its hierarchy.</returns>
    public static bool IsAssignableToGenericType(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type? givenType,
        Type? genericType)
    {
        if (givenType is null || genericType is null)
        {
            return false;
        }

        if (givenType == genericType || HasInterfaceThatMapsToGenericTypeDefinition(givenType, genericType))
        {
            return true;
        }

        // GetInterfaces() already includes inherited interfaces, so base types only need the definition check.
        for (Type? current = givenType; current is not null; current = current.BaseType)
        {
            if (MapsToGenericTypeDefinition(current, genericType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks whether a value of this type can be assigned to a <typeparamref name="TTarget"/>.
    /// </summary>
    /// <typeparam name="TTarget">The target type.</typeparam>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c> if assignable.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool IsAssignableTo<TTarget>(this Type type)
    {
        // Static call on purpose: on .NET 5+ 'type.IsAssignableTo(...)' binds to the built-in instance method,
        // which skips the null check below.
        return IsAssignableTo(type, typeof(TTarget));
    }

    /// <summary>
    /// Checks whether a value of this type can be assigned to <paramref name="targetType"/>.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="targetType">The target type.</param>
    /// <returns><c>true</c> if assignable.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="targetType"/> is <c>null</c>.</exception>
    public static bool IsAssignableTo(this Type type, Type targetType)
    {
        Check.NotNull(type);
        Check.NotNull(targetType);

        return targetType.IsAssignableFrom(type);
    }

    /// <summary>
    /// Gets "Full.Type.Name, AssemblyName" — the short assembly-qualified name, without version or key.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The type name with its assembly name.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static string GetFullNameWithAssemblyName(this Type type)
    {
        Check.NotNull(type);

        return $"{type.FullName}, {type.Assembly.GetName().Name}";
    }

    /// <summary>
    /// Checks whether the type is "complex" — not a primitive, enum, string, decimal, date/time, Guid or Uri
    /// (nullable versions included). Complex values have properties of their own.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c> if the type is complex.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool IsComplex(this Type type)
    {
        Check.NotNull(type);

        Type underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        return !(underlyingType.IsPrimitive
            || underlyingType.IsEnum
            || SimpleTypes.Contains(underlyingType)
            || NewerBclTypes.IsSimpleValue(underlyingType));
    }

    /// <summary>
    /// Gets the type name as you would write it in C#, for logs and error messages:
    /// <c>Dictionary&lt;string, List&lt;int&gt;&gt;</c> instead of <c>Dictionary`2</c>, <c>int?</c>, <c>string[]</c>,
    /// <c>(int, string)</c>, and <c>Outer.Inner</c> for nested types.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The readable name, without namespaces.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static string GetFriendlyName(this Type type)
    {
        Check.NotNull(type);

        return FriendlyTypeName.Of(type);
    }

    private static bool HasInterfaceThatMapsToGenericTypeDefinition(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] Type givenType,
        Type genericType)
    {
        return givenType.GetInterfaces()
            .Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == genericType);
    }

    private static bool MapsToGenericTypeDefinition(Type givenType, Type genericType)
    {
        return genericType.IsGenericTypeDefinition
            && givenType.IsGenericType
            && givenType.GetGenericTypeDefinition() == genericType;
    }
}
