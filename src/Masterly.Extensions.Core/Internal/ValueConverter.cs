using System;
using System.ComponentModel;
using System.Globalization;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Converts values between types using the invariant culture.
/// Handles enums (by name or number), nullable targets, and anything with a <see cref="TypeConverter"/>
/// (Guid, TimeSpan, DateTimeOffset, Version, Uri, ...), which <see cref="Convert.ChangeType(object, Type)"/> cannot.
/// </summary>
internal static class ValueConverter
{
    public static object? ConvertTo(object? value, Type targetType)
    {
        Check.NotNull(targetType);

        if (value is null)
        {
            return ConvertNull(targetType);
        }

        if (targetType.IsInstanceOfType(value))
        {
            return value;
        }

        Type underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (underlyingType.IsEnum)
        {
            return ConvertToEnum(value, underlyingType);
        }

        if (value is IConvertible && typeof(IConvertible).IsAssignableFrom(underlyingType))
        {
            return Convert.ChangeType(value, underlyingType, CultureInfo.InvariantCulture);
        }

        return ConvertWithTypeConverter(value, underlyingType);
    }

    private static object? ConvertNull(Type targetType)
    {
        if (!targetType.IsValueType || Nullable.GetUnderlyingType(targetType) is not null)
        {
            return null;
        }

        throw new InvalidCastException($"Cannot convert null to the non-nullable type '{targetType}'.");
    }

    private static object ConvertToEnum(object value, Type enumType)
    {
        if (value is string text)
        {
            return Enum.Parse(enumType, text.Trim(), ignoreCase: true);
        }

        Type numericType = Enum.GetUnderlyingType(enumType);
        object number = Convert.ChangeType(value, numericType, CultureInfo.InvariantCulture);
        return Enum.ToObject(enumType, number);
    }

    private static object ConvertWithTypeConverter(object value, Type targetType)
    {
        TypeConverter targetConverter = TypeDescriptor.GetConverter(targetType);
        if (targetConverter.CanConvertFrom(value.GetType()))
        {
            return targetConverter.ConvertFrom(null, CultureInfo.InvariantCulture, value)
                ?? throw CannotConvert(value, targetType);
        }

        TypeConverter sourceConverter = TypeDescriptor.GetConverter(value.GetType());
        if (sourceConverter.CanConvertTo(targetType))
        {
            return sourceConverter.ConvertTo(null, CultureInfo.InvariantCulture, value, targetType)
                ?? throw CannotConvert(value, targetType);
        }

        throw CannotConvert(value, targetType);
    }

    private static InvalidCastException CannotConvert(object value, Type targetType)
    {
        return new InvalidCastException($"Cannot convert a value of type '{value.GetType()}' to '{targetType}'.");
    }
}
