using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Member attributes, flag arithmetic and membership checks.
/// </summary>
public static partial class EnumExtensions
{
    /// <summary>
    /// Gets an attribute applied to the enum member that <paramref name="value"/> names.
    /// </summary>
    /// <example>
    /// <c>enum Status { [Description("On hold")] Pending }</c> →
    /// <c>Status.Pending.GetAttribute&lt;DescriptionAttribute&gt;()?.Description</c> returns <c>"On hold"</c>.
    /// </example>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="value">The enum value.</param>
    /// <returns>
    /// The attribute, or <c>null</c> when the member has none, the value is not a declared member, or it is a
    /// combination of flags.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    public static TAttribute? GetAttribute<TAttribute>(this Enum value)
        where TAttribute : Attribute
    {
        Check.NotNull(value);

        Type enumType = value.GetType();
        string? name = Enum.GetName(enumType, value);
        return name is null ? null : GetMemberField(enumType, name)?.GetCustomAttribute<TAttribute>();
    }

    /// <summary>
    /// Checks whether the value is a declared member of its enum. For a [Flags] enum, a combination counts when
    /// every set bit is a declared single-bit member; zero counts only when a member is declared for it.
    /// </summary>
    /// <example>
    /// <c>((DayOfWeek)9).IsDefined()</c> is <c>false</c>;
    /// <c>(FileAccess.Read | FileAccess.Write).IsDefined()</c> is <c>true</c>.
    /// </example>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns><c>true</c> if the value is made of declared members only.</returns>
    public static bool IsDefined<T>(this T value)
        where T : struct, Enum
    {
#if NET5_0_OR_GREATER
        if (Enum.IsDefined(value))
#else
        if (Enum.IsDefined(typeof(T), value))
#endif
        {
            return true;
        }

        Enum boxed = value;
        return IsExactFlagCombination(typeof(T), boxed, boxed.GetFlags().ToList());
    }

    /// <summary>
    /// Returns the value with the bits of <paramref name="flag"/> set.
    /// </summary>
    /// <example><c>FileAccess.Read.WithFlag(FileAccess.Write)</c> returns <c>ReadWrite</c>.</example>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="flag">The flag(s) to set.</param>
    /// <returns>The combined value.</returns>
    public static T WithFlag<T>(this T value, T flag)
        where T : struct, Enum
    {
        return FromBits<T>(ToBits(value) | ToBits(flag));
    }

    /// <summary>
    /// Returns the value with the bits of <paramref name="flag"/> cleared.
    /// </summary>
    /// <example><c>FileAccess.ReadWrite.WithoutFlag(FileAccess.Write)</c> returns <c>Read</c>.</example>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="flag">The flag(s) to clear.</param>
    /// <returns>The value without those bits.</returns>
    public static T WithoutFlag<T>(this T value, T flag)
        where T : struct, Enum
    {
        return FromBits<T>(ToBits(value) & ~ToBits(flag));
    }

    /// <summary>
    /// Checks whether at least one bit of <paramref name="flags"/> is set in the value.
    /// <see cref="Enum.HasFlag"/> requires all of them.
    /// </summary>
    /// <example><c>FileAccess.Read.HasAnyFlag(FileAccess.ReadWrite)</c> is <c>true</c>.</example>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="flags">The flags to look for. Zero never matches.</param>
    /// <returns><c>true</c> if the value and <paramref name="flags"/> share a bit.</returns>
    public static bool HasAnyFlag<T>(this T value, T flags)
        where T : struct, Enum
    {
        return (ToBits(value) & ToBits(flags)) != 0;
    }

    private static T FromBits<T>(ulong bits)
        where T : struct, Enum
    {
        return (T)Enum.ToObject(typeof(T), bits);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2070:Type.GetField requires PublicFields",
        Justification = "The trimmer keeps every field of an enum type it keeps, so the member is always found.")]
    private static FieldInfo? GetMemberField(Type enumType, string memberName)
    {
        return enumType.GetField(memberName, BindingFlags.Public | BindingFlags.Static);
    }
}
