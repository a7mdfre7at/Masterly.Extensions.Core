using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Questions about the shape of a type: nullable, numeric, record, anonymous, static, generic arguments.
/// </summary>
public static partial class TypeExtensions
{
    private const string RecordCloneMethodName = "<Clone>$";
    private const string RecordPrintMembersMethodName = "PrintMembers";
    private const string AnonymousTypeNameMarker = "AnonymousType";

    /// <summary>
    /// Checks whether the type is a <see cref="Nullable{T}"/>.
    /// </summary>
    /// <example><c>typeof(int?).IsNullableValueType()</c> is <c>true</c>; <c>typeof(string)</c> is
    /// <c>false</c>.</example>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c> for <c>Nullable&lt;T&gt;</c> only; reference types return <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool IsNullableValueType(this Type type)
    {
        Check.NotNull(type);

        return Nullable.GetUnderlyingType(type) is not null;
    }

    /// <summary>
    /// Gets <c>T</c> for a <see cref="Nullable{T}"/>, or the type itself otherwise.
    /// </summary>
    /// <example><c>typeof(int?).UnwrapNullable()</c> returns <c>typeof(int)</c>.</example>
    /// <param name="type">The type.</param>
    /// <returns>The underlying type, or <paramref name="type"/> when it is not nullable.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static Type UnwrapNullable(this Type type)
    {
        Check.NotNull(type);

        return Nullable.GetUnderlyingType(type) ?? type;
    }

    /// <summary>
    /// Gets what <c>default(T)</c> would be: <c>null</c> for reference and nullable types, a zeroed instance for
    /// other value types.
    /// </summary>
    /// <example><c>typeof(int).GetDefaultValue()</c> returns <c>0</c>; <c>typeof(int?)</c> returns
    /// <c>null</c>.</example>
    /// <param name="type">The type.</param>
    /// <returns>The default value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="type"/> has unbound generic parameters.</exception>
    public static object? GetDefaultValue(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] this Type type)
    {
        Check.NotNull(type);
        if (type.ContainsGenericParameters)
        {
            throw new ArgumentException($"Type '{type}' has unbound generic parameters.", nameof(type));
        }

        return type.IsValueType && !type.IsNullableValueType() ? Activator.CreateInstance(type) : null;
    }

    /// <summary>
    /// Checks whether the type is a compiler-generated anonymous type (<c>new { Name = "x" }</c>).
    /// </summary>
    /// <example><c>new { Id = 1 }.GetType().IsAnonymous()</c> is <c>true</c>.</example>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c> for C# and VB anonymous types.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool IsAnonymous(this Type type)
    {
        Check.NotNull(type);

        return type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)
            && type.Name.Contains(AnonymousTypeNameMarker, StringComparison.Ordinal)
            && (type.Name.StartsWith("<>", StringComparison.Ordinal)
                || type.Name.StartsWith("VB$", StringComparison.Ordinal));
    }

    /// <summary>
    /// Checks whether the type is a <c>record</c> class or a <c>record struct</c>.
    /// </summary>
    /// <remarks>
    /// Record classes are recognized by the compiler-generated <c>&lt;Clone&gt;$</c> method, record structs by
    /// their generated <c>PrintMembers(StringBuilder)</c> member. A hand-written struct that declares the same
    /// private method is reported as a record too.
    /// </remarks>
    /// <example><c>typeof(Point).IsRecord()</c> is <c>true</c> for <c>record Point(int X, int Y)</c>.</example>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c> for records and record structs.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool IsRecord(
        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)]
        this Type type)
    {
        Check.NotNull(type);

        if (type.IsValueType)
        {
            MethodInfo? printMembers = type.GetMethod(
                RecordPrintMembersMethodName,
                BindingFlags.NonPublic | BindingFlags.Instance,
                binder: null,
                new[] { typeof(StringBuilder) },
                modifiers: null);
            return printMembers is not null && printMembers.ReturnType == typeof(bool);
        }

        return type.IsClass
            && type.GetMethod(RecordCloneMethodName, BindingFlags.Public | BindingFlags.Instance) is not null;
    }

    /// <summary>
    /// Checks whether the type is a <c>static class</c> (abstract and sealed).
    /// </summary>
    /// <example><c>typeof(Math).IsStatic()</c> is <c>true</c>.</example>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c> for static classes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool IsStatic(this Type type)
    {
        Check.NotNull(type);

        return type.IsClass && type.IsAbstract && type.IsSealed;
    }

    /// <summary>
    /// Gets the type arguments the type supplies to an open generic type it is, inherits from, or implements.
    /// The type and its base classes are searched first, then its interfaces; the first match wins.
    /// </summary>
    /// <example>
    /// <c>typeof(List&lt;int&gt;).GetGenericArgumentsOf(typeof(IEnumerable&lt;&gt;))</c> returns
    /// <c>[typeof(int)]</c>; <c>typeof(Dictionary&lt;string,
    /// int&gt;).GetGenericArgumentsOf(typeof(IDictionary&lt;,&gt;))</c>
    /// returns <c>[typeof(string), typeof(int)]</c>.
    /// </example>
    /// <param name="type">The closed type to inspect.</param>
    /// <param name="openGenericType">The generic type definition, such as <c>typeof(IRepository&lt;&gt;)</c>.</param>
    /// <returns>The type arguments, or <c>null</c> when <paramref name="openGenericType"/> is not in the
    /// hierarchy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="openGenericType"/> is
    /// <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="openGenericType"/> is not a generic type
    /// definition.</exception>
    public static Type[]? GetGenericArgumentsOf(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type type,
        Type openGenericType)
    {
        Check.NotNull(type);
        Check.NotNull(openGenericType);
        if (!openGenericType.IsGenericTypeDefinition)
        {
            throw new ArgumentException(
                $"Type '{openGenericType}' is not a generic type definition such as typeof(IEnumerable<>).",
                nameof(openGenericType));
        }

        for (Type? current = type; current is not null; current = current.BaseType)
        {
            if (MapsToGenericTypeDefinition(current, openGenericType))
            {
                return current.GetGenericArguments();
            }
        }

        foreach (Type implemented in type.GetInterfaces())
        {
            if (MapsToGenericTypeDefinition(implemented, openGenericType))
            {
                return implemented.GetGenericArguments();
            }
        }

        return null;
    }

    /// <summary>
    /// Checks whether the type is numeric: the integer and floating-point primitives, <see cref="decimal"/>,
    /// <c>Half</c>, <c>Int128</c> and <c>UInt128</c>, or a <see cref="Nullable{T}"/> of one of them.
    /// Enums, <see cref="bool"/> and <see cref="char"/> are not numeric.
    /// </summary>
    /// <example><c>typeof(int?).IsNumeric()</c> is <c>true</c>; <c>typeof(DayOfWeek).IsNumeric()</c> is
    /// <c>false</c>.</example>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c> if the type holds a number.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <c>null</c>.</exception>
    public static bool IsNumeric(this Type type)
    {
        Check.NotNull(type);

        Type underlying = type.UnwrapNullable();
        return !underlying.IsEnum
            && (Type.GetTypeCode(underlying) is >= TypeCode.SByte and <= TypeCode.Decimal
                || NewerBclTypes.IsNumber(underlying));
    }
}
