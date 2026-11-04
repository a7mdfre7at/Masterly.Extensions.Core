using System.Diagnostics.CodeAnalysis;
using Masterly.Extensions.Core.Internal;

namespace System.Reflection;

/// <summary>
/// Reflection helpers for reading and writing properties by name.
/// </summary>
public static class ObjectExtensions
{
    /// <summary>
    /// Reads a public instance property by name.
    /// </summary>
    /// <param name="target">The object.</param>
    /// <param name="propertyName">The property name (case-sensitive).</param>
    /// <returns>The property value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="propertyName"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The type has no such property.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static object? GetPropertyValue(this object target, string propertyName)
    {
        Check.NotNull(target);

        return FindProperty(target, propertyName).GetValue(target);
    }

    /// <summary>
    /// Reads a public instance property by name and casts it to <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The expected property type.</typeparam>
    /// <param name="target">The object.</param>
    /// <param name="propertyName">The property name (case-sensitive).</param>
    /// <returns>The property value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="propertyName"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The type has no such property.</exception>
    /// <exception cref="InvalidCastException">The value is not a <typeparamref name="T"/>.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static T? GetPropertyValue<T>(this object target, string propertyName)
    {
        return (T?)target.GetPropertyValue(propertyName);
    }

    /// <summary>
    /// Writes a public instance property by name.
    /// </summary>
    /// <param name="target">The object.</param>
    /// <param name="value">The new value.</param>
    /// <param name="propertyName">The property name (case-sensitive).</param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="propertyName"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">The type has no such property, or it is read-only.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static void SetPropertyValue(this object target, object? value, string propertyName)
    {
        Check.NotNull(target);

        PropertyInfo property = FindProperty(target, propertyName);
        if (!property.CanWrite)
        {
            throw new ArgumentException(
                $"Property '{propertyName}' of type '{target.GetType()}' is read-only.",
                nameof(propertyName));
        }

        property.SetValue(target, value);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static PropertyInfo FindProperty(object target, string propertyName)
    {
        Check.NotNull(propertyName);

        return target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new ArgumentException(
                $"Type '{target.GetType()}' has no public property named '{propertyName}'.",
                nameof(propertyName));
    }
}
