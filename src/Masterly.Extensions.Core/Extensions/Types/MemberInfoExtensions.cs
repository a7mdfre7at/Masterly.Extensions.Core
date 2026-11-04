using System.Collections.Generic;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Reflection;

/// <summary>
/// Attribute lookups on any <see cref="MemberInfo"/>: types, properties, methods, fields, events, constructors.
/// </summary>
public static class MemberInfoExtensions
{
    /// <summary>
    /// Gets the single <typeparamref name="TAttribute"/> applied to the member, looking at inherited members too.
    /// </summary>
    /// <example>
    /// <c>typeof(Order).GetProperty("Total")!.GetAttribute&lt;RangeAttribute&gt;()?.Minimum</c>.
    /// </example>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="member">The type, property, method, field, event or constructor.</param>
    /// <returns>The attribute, or <c>null</c> when the member does not have it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="member"/> is <c>null</c>.</exception>
    /// <exception cref="AmbiguousMatchException">The attribute is applied more than once.</exception>
    public static TAttribute? GetAttribute<TAttribute>(this MemberInfo member)
        where TAttribute : Attribute
    {
        return member.GetAttribute<TAttribute>(inherit: true);
    }

    /// <summary>
    /// Gets the single <typeparamref name="TAttribute"/> applied to the member.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="member">The type, property, method, field, event or constructor.</param>
    /// <param name="inherit">
    /// <c>true</c> to also look at the base types (for types) or overridden members (for methods and properties).
    /// </param>
    /// <returns>The attribute, or <c>null</c> when the member does not have it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="member"/> is <c>null</c>.</exception>
    /// <exception cref="AmbiguousMatchException">The attribute is applied more than once.</exception>
    public static TAttribute? GetAttribute<TAttribute>(this MemberInfo member, bool inherit)
        where TAttribute : Attribute
    {
        Check.NotNull(member);

        return member.GetCustomAttribute<TAttribute>(inherit);
    }

    /// <summary>
    /// Gets every <typeparamref name="TAttribute"/> applied to the member, including inherited ones.
    /// </summary>
    /// <example><c>typeof(Controller).GetAttributes&lt;AuthorizeAttribute&gt;()</c>.</example>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="member">The type, property, method, field, event or constructor.</param>
    /// <returns>The attributes in declaration order; empty when the member has none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="member"/> is <c>null</c>.</exception>
    public static IReadOnlyList<TAttribute> GetAttributes<TAttribute>(this MemberInfo member)
        where TAttribute : Attribute
    {
        Check.NotNull(member);

        return member.GetCustomAttributes<TAttribute>(inherit: true).ToList();
    }

    /// <summary>
    /// Checks whether the member has a <typeparamref name="TAttribute"/>, inherited ones included.
    /// </summary>
    /// <example><c>typeof(LegacyService).HasAttribute&lt;ObsoleteAttribute&gt;()</c>.</example>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="member">The type, property, method, field, event or constructor.</param>
    /// <returns><c>true</c> if the attribute is applied at least once.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="member"/> is <c>null</c>.</exception>
    public static bool HasAttribute<TAttribute>(this MemberInfo member)
        where TAttribute : Attribute
    {
        Check.NotNull(member);

        return member.IsDefined(typeof(TAttribute), inherit: true);
    }
}
