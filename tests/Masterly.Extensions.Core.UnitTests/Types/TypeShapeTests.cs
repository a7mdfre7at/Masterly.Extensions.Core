using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

internal record PositionalRecord(int X, int Y);

internal record DerivedRecord(int X, int Y, int Z) : PositionalRecord(X, Y);

internal record struct RecordStruct(int Width, int Height);

internal readonly record struct ReadOnlyRecordStruct(int Value);

internal sealed class PlainClass
{
    public int X { get; set; }
}

internal struct PlainStruct
{
    public int X { get; set; }
}

internal static class PlainStaticClass
{
}

internal interface IDictionaryLike : IDictionary<string, int>
{
}

public sealed class TypeShapeTests
{
    [Theory]
    [InlineData(typeof(int?), true)]
    [InlineData(typeof(DateTime?), true)]
    [InlineData(typeof(int), false)]
    [InlineData(typeof(string), false)]
    [InlineData(typeof(Nullable<>), false)]
    public void IsNullableValueType_ShouldRecognizeNullableOfT(Type type, bool expected)
    {
        // Act
        bool result = type.IsNullableValueType();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsNullableValueType_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.IsNullableValueType();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(typeof(int?), typeof(int))]
    [InlineData(typeof(Guid?), typeof(Guid))]
    [InlineData(typeof(int), typeof(int))]
    [InlineData(typeof(string), typeof(string))]
    public void UnwrapNullable_ShouldReturnUnderlyingTypeOrSelf(Type type, Type expected)
    {
        // Act
        Type result = type.UnwrapNullable();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void UnwrapNullable_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.UnwrapNullable();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(typeof(int), 0)]
    [InlineData(typeof(bool), false)]
    [InlineData(typeof(double), 0.0)]
    [InlineData(typeof(int?), null)]
    [InlineData(typeof(string), null)]
    [InlineData(typeof(PlainClass), null)]
    public void GetDefaultValue_ShouldMatchDefaultKeyword(Type type, object? expected)
    {
        // Act
        object? result = type.GetDefaultValue();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void GetDefaultValue_WhenTypeIsStruct_ShouldReturnZeroedInstance()
    {
        // Act
        object? result = typeof(Guid).GetDefaultValue();

        // Assert
        result.Should().Be(Guid.Empty);
    }

    [Fact]
    public void GetDefaultValue_WhenTypeHasUnboundGenericParameters_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => typeof(KeyValuePair<,>).GetDefaultValue();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("type");
    }

    [Fact]
    public void GetDefaultValue_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.GetDefaultValue();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Fact]
    public void IsAnonymous_WhenTypeIsAnonymous_ShouldReturnTrue()
    {
        // Arrange
        Type type = new { Id = 1, Name = "x" }.GetType();

        // Act
        bool result = type.IsAnonymous();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsAnonymous_WhenAnonymousTypeHasNoProperties_ShouldReturnTrue()
    {
        // Arrange
        Type type = new { }.GetType();

        // Act
        bool result = type.IsAnonymous();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(typeof(PlainClass))]
    [InlineData(typeof(PositionalRecord))]
    [InlineData(typeof(string))]
    [InlineData(typeof(List<int>))]
    public void IsAnonymous_WhenTypeIsDeclared_ShouldReturnFalse(Type type)
    {
        // Act
        bool result = type.IsAnonymous();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsAnonymous_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.IsAnonymous();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(typeof(PositionalRecord), true)]
    [InlineData(typeof(DerivedRecord), true)]
    [InlineData(typeof(RecordStruct), true)]
    [InlineData(typeof(ReadOnlyRecordStruct), true)]
    [InlineData(typeof(PlainClass), false)]
    [InlineData(typeof(PlainStruct), false)]
    [InlineData(typeof(int), false)]
    [InlineData(typeof(string), false)]
    [InlineData(typeof(IDisposable), false)]
    public void IsRecord_ShouldRecognizeRecordClassesAndRecordStructs(Type type, bool expected)
    {
        // Act
        bool result = type.IsRecord();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsRecord_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.IsRecord();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(typeof(Math), true)]
    [InlineData(typeof(PlainStaticClass), true)]
    [InlineData(typeof(string), false)]
    [InlineData(typeof(SomeClassA), false)]
    [InlineData(typeof(IDisposable), false)]
    [InlineData(typeof(int), false)]
    public void IsStatic_ShouldRecognizeStaticClasses(Type type, bool expected)
    {
        // Act
        bool result = type.IsStatic();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsStatic_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.IsStatic();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenInterfaceIsImplemented_ShouldReturnItsArguments()
    {
        // Act
        Type[]? result = typeof(List<int>).GetGenericArgumentsOf(typeof(IEnumerable<>));

        // Assert
        result.Should().Equal(typeof(int));
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenInterfaceHasTwoArguments_ShouldReturnBothInOrder()
    {
        // Act
        Type[]? result = typeof(Dictionary<string, int>).GetGenericArgumentsOf(typeof(IDictionary<,>));

        // Assert
        result.Should().Equal(typeof(string), typeof(int));
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenTypeItselfMatches_ShouldReturnItsArguments()
    {
        // Act
        Type[]? result = typeof(List<int>).GetGenericArgumentsOf(typeof(List<>));

        // Assert
        result.Should().Equal(typeof(int));
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenBaseClassMatches_ShouldReturnItsArguments()
    {
        // Act
        Type[]? result = typeof(SomeAssignableToGenericClassC).GetGenericArgumentsOf(typeof(SomeGenericClassC<>));

        // Assert
        result.Should().Equal(typeof(SomeClassB));
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenInterfaceIsInheritedFromBaseClass_ShouldReturnItsArguments()
    {
        // Act
        Type[]? result = typeof(DerivedRepository).GetGenericArgumentsOf(typeof(IRepository<>));

        // Assert
        result.Should().Equal(typeof(SomeClassB));
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenInterfaceExtendsGenericInterface_ShouldReturnItsArguments()
    {
        // Act
        Type[]? result = typeof(IDictionaryLike).GetGenericArgumentsOf(typeof(IDictionary<,>));

        // Assert
        result.Should().Equal(typeof(string), typeof(int));
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenTypeIsUnrelated_ShouldReturnNull()
    {
        // Act
        Type[]? result = typeof(List<int>).GetGenericArgumentsOf(typeof(IDictionary<,>));

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenOpenGenericTypeIsClosed_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => typeof(List<int>).GetGenericArgumentsOf(typeof(IEnumerable<int>));

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("openGenericType");
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.GetGenericArgumentsOf(typeof(IEnumerable<>));

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Fact]
    public void GetGenericArgumentsOf_WhenOpenGenericTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => typeof(List<int>).GetGenericArgumentsOf(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("openGenericType");
    }

    [Theory]
    [InlineData(typeof(sbyte), true)]
    [InlineData(typeof(byte), true)]
    [InlineData(typeof(short), true)]
    [InlineData(typeof(ushort), true)]
    [InlineData(typeof(int), true)]
    [InlineData(typeof(uint), true)]
    [InlineData(typeof(long), true)]
    [InlineData(typeof(ulong), true)]
    [InlineData(typeof(float), true)]
    [InlineData(typeof(double), true)]
    [InlineData(typeof(decimal), true)]
    [InlineData(typeof(Half), true)]
    [InlineData(typeof(Int128), true)]
    [InlineData(typeof(UInt128), true)]
    [InlineData(typeof(int?), true)]
    [InlineData(typeof(decimal?), true)]
    [InlineData(typeof(bool), false)]
    [InlineData(typeof(char), false)]
    [InlineData(typeof(string), false)]
    [InlineData(typeof(DateTime), false)]
    [InlineData(typeof(DayOfWeek), false)]
    [InlineData(typeof(object), false)]
    public void IsNumeric_ShouldRecognizeNumberTypes(Type type, bool expected)
    {
        // Act
        bool result = type.IsNumeric();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsNumeric_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.IsNumeric();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }
}
