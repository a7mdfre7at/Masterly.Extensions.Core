using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for enums.
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Gets the text of the member's <see cref="DescriptionAttribute"/>, or the member name if it has none.
    /// For a combination of flags, the descriptions are joined with ", ".
    /// </summary>
    /// <example>
    /// <c>enum Status { [Description("Waiting for payment")] Pending }</c> →
    /// <c>Status.Pending.GetDescription()</c> returns <c>"Waiting for payment"</c>.
    /// </example>
    /// <param name="value">The enum value.</param>
    /// <returns>The description.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    public static string GetDescription(this Enum value)
    {
        Check.NotNull(value);

        Type enumType = value.GetType();
        string? name = Enum.GetName(enumType, value);
        if (name is not null)
        {
            return DescribeMember(enumType, name);
        }

        List<Enum> flags = value.GetFlags().ToList();
        if (!IsExactFlagCombination(enumType, value, flags))
        {
            return value.ToString();
        }

        return string.Join(", ", flags.Select(flag => DescribeMember(enumType, flag.ToString())));
    }

    /// <summary>
    /// Splits a [Flags] value into the individual single-bit members it contains.
    /// </summary>
    /// <example><c>(FileAccess.Read | FileAccess.Write).GetFlags()</c> returns <c>[Read, Write]</c>.</example>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="value">The combined value.</param>
    /// <returns>The single-bit members that are set, in declaration order. A zero value returns none.</returns>
    public static IReadOnlyList<T> GetFlags<T>(this T value)
        where T : struct, Enum
    {
        return ((Enum)value).GetFlags().Cast<T>().ToList();
    }

    private static IEnumerable<Enum> GetFlags(this Enum value)
    {
        ulong bits = ToBits(value);

        return Enum.GetValues(value.GetType())
            .Cast<Enum>()
            .Where(member => IsSingleBitSetIn(member, bits));
    }

    private static bool IsSingleBitSetIn(Enum member, ulong bits)
    {
        ulong memberBits = ToBits(member);
        bool isSingleBit = memberBits != 0 && (memberBits & (memberBits - 1)) == 0;
        return isSingleBit && (bits & memberBits) == memberBits;
    }

    // Only a [Flags] value made entirely of known members is described as a list; anything else
    // (undefined values, unknown bits) falls back to the number, the same as Enum.ToString().
    private static bool IsExactFlagCombination(Type enumType, Enum value, List<Enum> flags)
    {
        if (flags.Count == 0 || !enumType.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            return false;
        }

        ulong combinedBits = flags.Aggregate(0UL, (bits, flag) => bits | ToBits(flag));
        return combinedBits == ToBits(value);
    }

    // Reads the raw bits of any enum, including signed ones with negative values (which Convert.ToUInt64 rejects).
    private static ulong ToBits(Enum value)
    {
        return Type.GetTypeCode(Enum.GetUnderlyingType(value.GetType())) == TypeCode.UInt64
            ? Convert.ToUInt64(value, CultureInfo.InvariantCulture)
            : unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture));
    }

    private static string DescribeMember(Type enumType, string memberName)
    {
        FieldInfo? field = enumType.GetField(memberName, BindingFlags.Public | BindingFlags.Static);
        DescriptionAttribute? attribute = field?.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description ?? memberName;
    }
}
