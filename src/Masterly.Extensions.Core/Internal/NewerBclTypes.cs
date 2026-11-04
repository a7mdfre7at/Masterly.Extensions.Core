using System;
using System.Collections.Generic;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Recognizes value types added after netstandard2.1 (DateOnly, TimeOnly, Half, Int128, UInt128) by name,
/// so the netstandard2.1 build of the library treats them correctly when it runs on .NET 6+.
/// </summary>
internal static class NewerBclTypes
{
    private static readonly HashSet<string> NumericTypeNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "System.Half",
        "System.Int128",
        "System.UInt128",
    };

    private static readonly HashSet<string> DateTypeNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "System.DateOnly",
        "System.TimeOnly",
    };

    public static bool IsNumber(Type type)
    {
        return type.FullName is { } name && NumericTypeNames.Contains(name);
    }

    public static bool IsSimpleValue(Type type)
    {
        return type.FullName is { } name && (NumericTypeNames.Contains(name) || DateTypeNames.Contains(name));
    }
}
