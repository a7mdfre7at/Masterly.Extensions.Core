using System.Collections;
using System.Globalization;
using System.Linq;

namespace System;

/// <summary>
/// One property that differs between two objects. Returned by <see cref="ObjectExtensions.CompareProperties{T}"/>.
/// </summary>
public sealed class PropertyChange
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PropertyChange"/> class.
    /// </summary>
    /// <param name="propertyName">The property name.</param>
    /// <param name="oldValue">The value before.</param>
    /// <param name="newValue">The value after.</param>
    /// <exception cref="ArgumentNullException"><paramref name="propertyName"/> is <c>null</c>.</exception>
    public PropertyChange(string propertyName, object? oldValue, object? newValue)
    {
        PropertyName = propertyName ?? throw new ArgumentNullException(nameof(propertyName));
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>
    /// Gets the property name.
    /// </summary>
    public string PropertyName { get; }

    /// <summary>
    /// Gets the value before the change.
    /// </summary>
    public object? OldValue { get; }

    /// <summary>
    /// Gets the value after the change.
    /// </summary>
    public object? NewValue { get; }

    /// <summary>
    /// Describes the change for logs: <c>Email: "a@x.com" -> "b@x.com"</c>.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"{PropertyName}: {Describe(OldValue)} -> {Describe(NewValue)}";
    }

    private static string Describe(object? value)
    {
        return value switch
        {
            null => "null",
            string text => $"\"{text}\"",
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            IEnumerable items => $"[{string.Join(", ", items.Cast<object?>().Select(Describe))}]",
            _ => value.ToString() ?? string.Empty,
        };
    }
}
