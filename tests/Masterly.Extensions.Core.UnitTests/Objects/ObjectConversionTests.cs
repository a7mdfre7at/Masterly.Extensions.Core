using System;
using System.ComponentModel;
using System.Globalization;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

public sealed class ObjectConversionTests
{
    [Fact]
    public void ToOfT_WhenOnlyTheSourceTypeConverterCanConvert_ShouldUseIt()
    {
        // Arrange: DoubleConverter cannot read a Celsius, but CelsiusConverter can write a double.
        Celsius temperature = new Celsius(21.5);

        // Act
        double result = temperature.To<double>();

        // Assert
        result.ShouldBe(21.5);
    }

    [Fact]
    public void ToOfT_WhenTheSourceTypeConverterReturnsNull_ShouldThrowInvalidCastException()
    {
        // Arrange
        Celsius unknown = new Celsius(double.NaN);

        // Act
        Action act = () => unknown.To<double>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*Celsius*Double*");
    }

    [Fact]
    public void ToOfT_WhenTheTargetTypeConverterReadsTheValue_ShouldUseIt()
    {
        // Act
        Celsius result = "18.5".To<Celsius>();

        // Assert
        result.Degrees.ShouldBe(18.5);
    }

    [Fact]
    public void ToOfT_WhenTheTargetTypeConverterReturnsNull_ShouldThrowInvalidCastException()
    {
        // Act
        Action act = () => CelsiusConverter.Unknown.To<Celsius>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*String*Celsius*");
    }
}

[TypeConverter(typeof(CelsiusConverter))]
public readonly struct Celsius
{
    public Celsius(double degrees)
    {
        Degrees = degrees;
    }

    public double Degrees { get; }
}

// Reads a Celsius from text and writes it as a double; "unknown" and NaN convert to null.
public sealed class CelsiusConverter : TypeConverter
{
    public const string Unknown = "unknown";

    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return sourceType == typeof(string);
    }

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        string text = (string)value;
        return text == Unknown ? null : new Celsius(double.Parse(text, CultureInfo.InvariantCulture));
    }

    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
    {
        return destinationType == typeof(double);
    }

    public override object? ConvertTo(
        ITypeDescriptorContext? context,
        CultureInfo? culture,
        object? value,
        Type destinationType)
    {
        double degrees = ((Celsius)value!).Degrees;
        return double.IsNaN(degrees) ? null : degrees;
    }
}
