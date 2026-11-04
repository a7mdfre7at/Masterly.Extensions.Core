using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Writes type names the way C# source does: keywords, generic arguments, arrays, nullables, tuples,
/// <c>ref</c> types and pointers.
/// </summary>
internal static class FriendlyTypeName
{
    private const char GenericArityMarker = '`';
    private const string ValueTupleNamePrefix = "ValueTuple`";

    // ValueTuple`8 holds seven elements and a nested tuple (TRest) with the rest.
    private const int TupleRestIndex = 7;

    private static readonly Dictionary<Type, string> Keywords = new Dictionary<Type, string>
    {
        [typeof(bool)] = "bool", [typeof(byte)] = "byte", [typeof(sbyte)] = "sbyte", [typeof(char)] = "char",
        [typeof(short)] = "short", [typeof(ushort)] = "ushort", [typeof(int)] = "int", [typeof(uint)] = "uint",
        [typeof(long)] = "long", [typeof(ulong)] = "ulong", [typeof(float)] = "float", [typeof(double)] = "double",
        [typeof(decimal)] = "decimal", [typeof(string)] = "string", [typeof(object)] = "object",
        [typeof(void)] = "void", [typeof(nint)] = "nint", [typeof(nuint)] = "nuint",
    };

    public static string Of(Type type)
    {
        if (Keywords.TryGetValue(type, out string? keyword))
        {
            return keyword;
        }

        if (type.IsArray)
        {
            return ArrayName(type);
        }

        if (type.IsByRef && type.GetElementType() is { } referencedType)
        {
            return $"ref {Of(referencedType)}";
        }

        if (type.IsPointer && type.GetElementType() is { } pointedAtType)
        {
            return $"{Of(pointedAtType)}*";
        }

        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return $"{Of(underlying)}?";
        }

        if (type.IsGenericParameter)
        {
            return type.Name;
        }

        return TryGetTupleElements(type, out IReadOnlyList<Type> elements)
            ? $"({string.Join(", ", elements.Select(Of))})"
            : NamedType(type);
    }

    // C# writes rank specifiers outermost first: int[][,] is an array of int[,].
    private static string ArrayName(Type arrayType)
    {
        StringBuilder rankSpecifiers = new StringBuilder();
        Type current = arrayType;

        while (current.IsArray && current.GetElementType() is { } elementType)
        {
            rankSpecifiers.Append('[').Append(',', current.GetArrayRank() - 1).Append(']');
            current = elementType;
        }

        return $"{Of(current)}{rankSpecifiers}";
    }

    // Nested generic types share their declaring type's arguments, so arguments are handed out level by level.
    private static string NamedType(Type type)
    {
        Type[] arguments = type.GetGenericArguments();
        List<string> parts = new List<string>();
        int used = arguments.Length;

        for (Type? current = type; current is not null; current = current.DeclaringType)
        {
            int arityIndex = current.Name.IndexOf(GenericArityMarker);
            string name = arityIndex < 0 ? current.Name : current.Name.Substring(0, arityIndex);
            int arity = arityIndex < 0
                ? 0
                : int.Parse(current.Name.Substring(arityIndex + 1), CultureInfo.InvariantCulture);
            used -= arity;

            string generics = arity == 0
                ? string.Empty
                : $"<{string.Join(", ", arguments.Skip(used).Take(arity).Select(FormatArgument))}>";
            parts.Insert(0, $"{name}{generics}");
        }

        return string.Join(".", parts);
    }

    private static string FormatArgument(Type argument)
    {
        return argument.IsGenericParameter ? argument.Name : Of(argument);
    }

    // Flattens the TRest chain of long tuples, so an eight-element tuple reads (int, ..., int) like in C#.
    // A ValueTuple`8 whose TRest is not itself a tuple has no tuple syntax and is written as a named type.
    private static bool TryGetTupleElements(Type type, out IReadOnlyList<Type> elements)
    {
        elements = Array.Empty<Type>();
        if (!IsValueTuple(type))
        {
            return false;
        }

        Type[] arguments = type.GetGenericArguments();
        if (arguments.Length <= TupleRestIndex)
        {
            elements = arguments;
            return true;
        }

        if (!TryGetTupleElements(arguments[TupleRestIndex], out IReadOnlyList<Type> restElements))
        {
            return false;
        }

        elements = arguments.Take(TupleRestIndex).Concat(restElements).ToList();
        return true;
    }

    private static bool IsValueTuple(Type type)
    {
        return type.IsGenericType
            && type.Namespace == "System"
            && type.Name.StartsWith(ValueTupleNamePrefix, StringComparison.Ordinal);
    }
}
