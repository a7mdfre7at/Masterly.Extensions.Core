using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;
using LibraryTypeExtensions = System.TypeExtensions;

namespace Masterly.Extensions.Core.UnitTests.Types;

internal interface ISomeInterfaceA
{
}

internal interface ISomeInterfaceB : ISomeInterfaceA
{
}

internal interface IRepository<T>
{
}

internal abstract class SomeClassA
{
}

internal sealed class SomeClassB : SomeClassA, ISomeInterfaceB
{
}

internal class SomeGenericClassC<T>
{
}

internal sealed class SomeAssignableToGenericClassC : SomeGenericClassC<SomeClassB>
{
}

internal class RepositoryBase : IRepository<SomeClassB>
{
}

internal sealed class DerivedRepository : RepositoryBase
{
}

public sealed class TypeExtensionsTests
{
    [Fact]
    public void GetInterfacesAndAbstractClasses_WhenTypeHasInterfacesAndAbstractBase_ShouldReturnAllThree()
    {
        // Arrange
        Type type = typeof(SomeClassB);

        // Act
        Type[] result = type.GetInterfacesAndAbstractClasses();

        // Assert
        result.Should().BeEquivalentTo(new[] { typeof(ISomeInterfaceA), typeof(ISomeInterfaceB), typeof(SomeClassA) });
    }

    [Theory]
    [InlineData(typeof(ISomeInterfaceB))]
    [InlineData(typeof(object))]
    public void GetInterfacesAndAbstractClasses_WhenTypeHasNoBaseType_ShouldReturnEmpty(Type type)
    {
        // Act
        Type[] result = type.GetInterfacesAndAbstractClasses();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetInterfacesAndAbstractClasses_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.GetInterfacesAndAbstractClasses();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(typeof(SomeAssignableToGenericClassC), typeof(SomeGenericClassC<>))]
    [InlineData(typeof(List<int>), typeof(IEnumerable<>))]
    [InlineData(typeof(List<int>), typeof(List<>))]
    [InlineData(typeof(DerivedRepository), typeof(IRepository<>))]
    [InlineData(typeof(List<>), typeof(List<>))]
    public void IsAssignableToGenericType_WhenTypeMatchesGenericDefinition_ShouldReturnTrue(
        Type givenType,
        Type genericType)
    {
        // Act
        bool result = givenType.IsAssignableToGenericType(genericType);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(typeof(int), typeof(IEnumerable<>))]
    [InlineData(typeof(SomeClassB), typeof(SomeGenericClassC<>))]
    [InlineData(typeof(List<int>), typeof(IDictionary<,>))]
    public void IsAssignableToGenericType_WhenTypeDoesNotMatch_ShouldReturnFalse(Type givenType, Type genericType)
    {
        // Act
        bool result = givenType.IsAssignableToGenericType(genericType);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsAssignableToGenericType_WhenGivenTypeIsNull_ShouldReturnFalse()
    {
        // Arrange
        Type? givenType = null;

        // Act
        bool result = givenType.IsAssignableToGenericType(typeof(IEnumerable<>));

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsAssignableToGenericType_WhenGenericTypeIsNull_ShouldReturnFalse()
    {
        // Act
        bool result = typeof(List<int>).IsAssignableToGenericType(null);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsAssignableToOfT_WhenTypeDerivesFromTarget_ShouldReturnTrue()
    {
        // Act
        bool result = typeof(SomeClassB).IsAssignableTo<SomeClassA>();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsAssignableToOfT_WhenTypeIsUnrelated_ShouldReturnFalse()
    {
        // Act
        bool result = typeof(string).IsAssignableTo<int>();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsAssignableToOfT_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.IsAssignableTo<object>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(typeof(SomeClassB), typeof(ISomeInterfaceA), true)]
    [InlineData(typeof(int), typeof(object), true)]
    [InlineData(typeof(object), typeof(string), false)]
    public void IsAssignableTo_WhenCalledWithTargetType_ShouldMatchAssignability(
        Type type,
        Type targetType,
        bool expected)
    {
        // Act (static call: Type has an instance IsAssignableTo on .NET 5+ that would win otherwise)
        bool result = LibraryTypeExtensions.IsAssignableTo(type, targetType);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsAssignableTo_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => LibraryTypeExtensions.IsAssignableTo(null!, typeof(object));

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Fact]
    public void IsAssignableTo_WhenTargetTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => LibraryTypeExtensions.IsAssignableTo(typeof(object), null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("targetType");
    }

    [Fact]
    public void GetFullNameWithAssemblyName_WhenCalled_ShouldReturnFullNameAndShortAssemblyName()
    {
        // Arrange
        Type type = typeof(SomeClassA);
        string? assemblyName = type.Assembly.GetName().Name;

        // Act
        string result = type.GetFullNameWithAssemblyName();

        // Assert
        result.Should().Be($"{type.FullName}, {assemblyName}");
    }

    [Fact]
    public void GetFullNameWithAssemblyName_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.GetFullNameWithAssemblyName();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(typeof(SomeClassA))]
    [InlineData(typeof(SomeClassB))]
    [InlineData(typeof(ISomeInterfaceA))]
    [InlineData(typeof(List<int>))]
    [InlineData(typeof(int[]))]
    [InlineData(typeof(object))]
    public void IsComplex_WhenTypeHasPropertiesOfItsOwn_ShouldReturnTrue(Type type)
    {
        // Act
        bool result = type.IsComplex();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(typeof(int))]
    [InlineData(typeof(double))]
    [InlineData(typeof(bool))]
    [InlineData(typeof(string))]
    [InlineData(typeof(decimal))]
    [InlineData(typeof(DateTime))]
    [InlineData(typeof(DateTimeOffset))]
    [InlineData(typeof(TimeSpan))]
    [InlineData(typeof(Guid))]
    [InlineData(typeof(Uri))]
    [InlineData(typeof(DayOfWeek))]
    [InlineData(typeof(int?))]
    [InlineData(typeof(Guid?))]
    [InlineData(typeof(DayOfWeek?))]
    public void IsComplex_WhenTypeIsSimpleOrNullableSimple_ShouldReturnFalse(Type type)
    {
        // Act
        bool result = type.IsComplex();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsComplex_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.IsComplex();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }
}
