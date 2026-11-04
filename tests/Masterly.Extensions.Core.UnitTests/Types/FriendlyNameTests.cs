using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

public sealed class FriendlyNameTests
{
    public static TheoryData<Type, string> FriendlyNames => new TheoryData<Type, string>
    {
        { typeof(int), "int" },
        { typeof(string), "string" },
        { typeof(object), "object" },
        { typeof(bool), "bool" },
        { typeof(decimal), "decimal" },
        { typeof(void), "void" },
        { typeof(int?), "int?" },
        { typeof(int[]), "int[]" },
        { typeof(int[,]), "int[,]" },
        { typeof(int[][]), "int[][]" },
        { typeof(int[][,]), "int[][,]" },
        { typeof(int[,][]), "int[,][]" },
        { typeof(string[][][,,]), "string[][][,,]" },
        { typeof(List<int[,]>[][]), "List<int[,]>[][]" },
        { typeof(int?[]), "int?[]" },
        { typeof(List<int>), "List<int>" },
        { typeof(Dictionary<string, List<int?>>), "Dictionary<string, List<int?>>" },
        { typeof((int, string)), "(int, string)" },
        { typeof((int Id, List<string> Names)?), "(int, List<string>)?" },
        { typeof((int, int, int, int, int, int, int, string)), "(int, int, int, int, int, int, int, string)" },
        {
            typeof((int, int, int, int, int, int, int, int, int, int, int, int, int, int, string)),
            "(int, int, int, int, int, int, int, int, int, int, int, int, int, int, string)"
        },
        { typeof(List<(int, int, int, int, int, int, int, int)>), "List<(int, int, int, int, int, int, int, int)>" },
        {
            typeof(ValueTuple<int, int, int, int, int, int, int, int>),
            "ValueTuple<int, int, int, int, int, int, int, int>"
        },
        { typeof(ValueTuple<,,,,,,,>), "ValueTuple<T1, T2, T3, T4, T5, T6, T7, TRest>" },
        { typeof(Task<int>), "Task<int>" },
        { typeof(Task), "Task" },
        { typeof(DateTime), "DateTime" },
        { typeof(Guid?), "Guid?" },
        { typeof(List<>), "List<T>" },
        { typeof(Dictionary<,>), "Dictionary<TKey, TValue>" },
        { typeof(FriendlyWidget), "FriendlyWidget" },
        { typeof(FriendlyOuter<int>.Inner<string>), "FriendlyOuter<int>.Inner<string>" },
        { typeof(FriendlyOuter<int>.Plain), "FriendlyOuter<int>.Plain" },
        { typeof(FriendlyContainer.Box<long>), "FriendlyContainer.Box<long>" },
        { typeof(FriendlyContainer.Box<long>[]), "FriendlyContainer.Box<long>[]" },
    };

    [Theory]
    [MemberData(nameof(FriendlyNames))]
    public void GetFriendlyName_WhenCalled_ShouldReturnTheNameAsWrittenInCSharp(Type type, string expected)
    {
        // Act
        string result = type.GetFriendlyName();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void GetFriendlyName_WhenTypeIsByRef_ShouldWriteTheRefKeyword()
    {
        // Arrange
        Type type = typeof(List<string>).MakeByRefType();

        // Act
        string result = type.GetFriendlyName();

        // Assert
        result.Should().Be("ref List<string>");
    }

    [Fact]
    public void GetFriendlyName_WhenTypeIsAPointer_ShouldWriteTheElementTypeAndAStar()
    {
        // Arrange
        Type type = typeof(int).MakePointerType();

        // Act
        string result = type.GetFriendlyName();

        // Assert
        result.Should().Be("int*");
    }

    [Fact]
    public void GetFriendlyName_WhenTypeIsAnArrayOfPointersToPointers_ShouldWriteItAsInCSharp()
    {
        // Arrange
        Type type = typeof(int).MakePointerType().MakePointerType().MakeArrayType();

        // Act
        string result = type.GetFriendlyName();

        // Assert
        result.Should().Be("int**[]");
    }

    [Fact]
    public void GetFriendlyName_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Type type = null!;

        // Act
        Action act = () => type.GetFriendlyName();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Fact]
    public void GetFriendlyName_WhenTypeIsAGenericParameter_ShouldReturnItsName()
    {
        // Arrange
        Type parameter = typeof(Dictionary<,>).GetGenericArguments()[1];

        // Act
        string result = parameter.GetFriendlyName();

        // Assert
        result.Should().Be("TValue");
    }
}

public sealed class FriendlyWidget
{
}

public static class FriendlyContainer
{
    public sealed class Box<T>
    {
    }
}

public sealed class FriendlyOuter<T>
{
    public sealed class Inner<TInner>
    {
    }

    public sealed class Plain
    {
    }
}
