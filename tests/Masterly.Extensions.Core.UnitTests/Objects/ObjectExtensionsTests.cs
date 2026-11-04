using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using SystemObjectExtensions = System.ObjectExtensions;

namespace Masterly.Extensions.Core.UnitTests.Objects;

internal class Animal
{
}

internal sealed class Dog : Animal
{
}

internal sealed class Profile
{
    public Profile(string secret)
    {
        Secret = secret;
    }

    public string? Name { get; set; }

    public string? Email { get; set; }

    public int Age { get; set; }

    public string Fixed => "  fixed  ";

    private string Secret { get; }

    public string this[int index] => $"item {index}";
}

public sealed class ObjectExtensionsTests
{
    [Fact]
    public void IsOfT_WhenObjectIsExactType_ShouldReturnTrue()
    {
        // Arrange
        object value = "text";

        // Act
        bool result = value.Is<string>();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsOfT_WhenObjectIsDerivedType_ShouldReturnTrue()
    {
        // Arrange
        object value = new Dog();

        // Act
        bool result = value.Is<Animal>();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsOfT_WhenObjectImplementsInterface_ShouldReturnTrue()
    {
        // Arrange
        object value = new List<int>();

        // Act
        bool result = value.Is<IEnumerable<int>>();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsOfT_WhenObjectIsUnrelated_ShouldReturnFalse()
    {
        // Arrange
        object value = 42;

        // Act
        bool result = value.Is<string>();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsOfT_WhenObjectIsNull_ShouldReturnFalse()
    {
        // Arrange
        object? value = null;

        // Act
        bool result = value.Is<string>();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(typeof(Dog), true)]
    [InlineData(typeof(Animal), true)]
    [InlineData(typeof(object), true)]
    [InlineData(typeof(string), false)]
    public void IsType_WhenCalled_ShouldCountDerivedTypes(Type type, bool expected)
    {
        // Arrange
        object value = new Dog();

        // Act
        bool result = value.Is(type);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsType_WhenObjectIsNull_ShouldReturnFalse()
    {
        // Arrange
        object? value = null;

        // Act
        bool result = value.Is(typeof(object));

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsType_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object value = new Dog();

        // Act
        Action act = () => value.Is(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Fact]
    public void As_WhenObjectIsTargetType_ShouldReturnSameInstance()
    {
        // Arrange
        object value = new Dog();

        // Act
        Animal result = SystemObjectExtensions.As<Animal>(value);

        // Assert
        result.Should().BeSameAs(value);
    }

    [Fact]
    public void As_WhenObjectIsOtherType_ShouldThrowInvalidCastException()
    {
        // Arrange
        object value = new Dog();

        // Act
        Action act = () => SystemObjectExtensions.As<string>(value);

        // Assert
        act.Should().Throw<InvalidCastException>();
    }

    [Fact]
    public void As_WhenObjectIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object value = null!;

        // Act
        Action act = () => SystemObjectExtensions.As<string>(value);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("obj");
    }

    [Theory]
    [InlineData("1")]
    [InlineData("Monday")]
    [InlineData("monday")]
    [InlineData(" Monday ")]
    public void ToOfT_WhenTargetIsEnum_ShouldParseNameOrNumber(string value)
    {
        // Act
        DayOfWeek result = value.To<DayOfWeek>();

        // Assert
        result.Should().Be(DayOfWeek.Monday);
    }

    [Fact]
    public void ToOfT_WhenValueIsNumberAndTargetIsEnum_ShouldConvertNumber()
    {
        // Act
        DayOfWeek result = 5L.To<DayOfWeek>();

        // Assert
        result.Should().Be(DayOfWeek.Friday);
    }

    [Fact]
    public void ToOfT_WhenTargetIsGuid_ShouldParseText()
    {
        // Act
        Guid result = "7c9e6679-7425-40de-944b-e07fc1f90ae7".To<Guid>();

        // Assert
        result.Should().Be(new Guid("7c9e6679-7425-40de-944b-e07fc1f90ae7"));
    }

    [Fact]
    public void ToOfT_WhenTargetIsTimeSpan_ShouldParseText()
    {
        // Act
        TimeSpan result = "01:30:00".To<TimeSpan>();

        // Assert
        result.Should().Be(TimeSpan.FromMinutes(90));
    }

    [Fact]
    public void ToOfT_WhenTargetIsDateTimeOffset_ShouldParseText()
    {
        // Act
        DateTimeOffset result = "2024-01-02T03:04:05+02:00".To<DateTimeOffset>();

        // Assert
        result.Should().Be(new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)));
    }

    [Fact]
    public void ToOfT_WhenTargetIsNumber_ShouldConvert()
    {
        // Act
        int fromText = "42".To<int>();
        long fromInt = 42.To<long>();

        // Assert
        fromText.Should().Be(42);
        fromInt.Should().Be(42L);
    }

    [Fact]
    public void ToOfT_WhenCultureUsesDecimalComma_ShouldParseWithInvariantCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        decimal result = "1.5".To<decimal>();

        // Assert
        result.Should().Be(1.5m);
    }

    [Fact]
    public void ToOfT_WhenTextIsNotANumber_ShouldThrowFormatException()
    {
        // Act
        Action act = () => "abc".To<int>();

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void ToOfT_WhenNoConversionExists_ShouldThrowInvalidCastException()
    {
        // Arrange
        object value = new Dog();

        // Act
        Action act = () => value.To<int>();

        // Assert
        act.Should().Throw<InvalidCastException>();
    }

    [Fact]
    public void ToOfT_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object value = null!;

        // Act
        Action act = () => value.To<int>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("obj");
    }

    [Fact]
    public void ToType_WhenTargetIsNullableInt_ShouldConvertToUnderlyingValue()
    {
        // Act
        object result = "5".To(typeof(int?));

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public void ToType_WhenValueAlreadyHasTargetType_ShouldReturnSameInstance()
    {
        // Arrange
        object value = new Dog();

        // Act
        object result = value.To(typeof(Animal));

        // Assert
        result.Should().BeSameAs(value);
    }

    [Fact]
    public void ToType_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object value = null!;

        // Act
        Action act = () => value.To(typeof(int));

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("obj");
    }

    [Fact]
    public void ToType_WhenTypeIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "1".To(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("type");
    }

    [Theory]
    [InlineData(DayOfWeek.Monday, true)]
    [InlineData(DayOfWeek.Sunday, false)]
    public void IsIn_WhenValuesGiven_ShouldReturnWhetherItemIsOneOfThem(DayOfWeek day, bool expected)
    {
        // Act
        bool result = day.IsIn(DayOfWeek.Monday, DayOfWeek.Friday);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsIn_WhenItemIsNullAndValuesContainNull_ShouldReturnTrue()
    {
        // Arrange
        string? item = null;

        // Act
        bool result = item.IsIn("a", null);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsIn_WhenSequenceGiven_ShouldSearchIt()
    {
        // Arrange
        IEnumerable<int> items = new List<int> { 1, 2, 3 };

        // Act
        bool result = 2.IsIn(items);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsIn_WhenSequenceIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => 1.IsIn((IEnumerable<int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("items");
    }

    [Fact]
    public void IsIn_WhenArrayIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => 1.IsIn((int[])null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void IsIn_WhenArrayIsNull_ShouldReportListParameterName()
    {
        // Act
        Action act = () => 1.IsIn((int[])null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("list");
    }

    [Theory]
    [InlineData(true, 10)]
    [InlineData(false, 5)]
    public void If_WhenFuncGiven_ShouldApplyItOnlyWhenConditionIsTrue(bool condition, int expected)
    {
        // Act
        int result = 5.If(condition, x => x * 2);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void If_WhenActionGiven_ShouldRunItOnlyWhenConditionIsTrueAndReturnObject(bool condition, int expectedCalls)
    {
        // Arrange
        List<int> calls = new List<int>();

        // Act
        List<int> result = calls.If(condition, list => list.Add(1));

        // Assert
        result.Should().BeSameAs(calls);
        calls.Should().HaveCount(expectedCalls);
    }

    [Fact]
    public void If_WhenFuncIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => 5.If(false, (Func<int, int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("func");
    }

    [Fact]
    public void If_WhenActionIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => 5.If(false, (Action<int>)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("action");
    }

    [Fact]
    public void AsDictionary_WhenUsingDefaults_ShouldReadPublicPropertiesAndSkipIndexers()
    {
        // Arrange
        Profile profile = new Profile("hidden") { Name = "Ahmad", Email = null, Age = 30 };

        // Act
        IDictionary<string, object?> result = profile.AsDictionary();

        // Assert
        result.Should().BeEquivalentTo(new Dictionary<string, object?>
        {
            ["Name"] = "Ahmad",
            ["Email"] = null,
            ["Age"] = 30,
            ["Fixed"] = "  fixed  ",
        });
    }

    [Fact]
    public void AsDictionary_WhenBindingFlagsIncludeNonPublic_ShouldIncludePrivateProperties()
    {
        // Arrange
        Profile profile = new Profile("hidden");

        // Act
        IDictionary<string, object?> result =
            profile.AsDictionary(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        // Assert
        result.Should().Contain("Secret", "hidden");
        result.Should().NotContainKey("Item");
    }

    [Fact]
    public void AsDictionary_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object source = null!;

        // Act
        Action act = () => source.AsDictionary();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void TrimStringProperties_WhenCalled_ShouldTrimWritableStringsAndSkipReadOnlyAndNull()
    {
        // Arrange
        Profile profile = new Profile("hidden") { Name = "  Ahmad  ", Email = null, Age = 1 };

        // Act
        profile.TrimStringProperties();

        // Assert
        profile.Name.Should().Be("Ahmad");
        profile.Email.Should().BeNull();
        profile.Fixed.Should().Be("  fixed  ");
    }

    [Fact]
    public void TrimStringProperties_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object source = null!;

        // Act
        Action act = () => source.TrimStringProperties();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData((sbyte)1)]
    [InlineData((byte)1)]
    [InlineData((short)1)]
    [InlineData((ushort)1)]
    [InlineData(1)]
    [InlineData(1u)]
    [InlineData(1L)]
    [InlineData(1UL)]
    [InlineData(1.5f)]
    [InlineData(1.5d)]
    public void IsNumber_WhenValueIsNumeric_ShouldReturnTrue(object value)
    {
        // Act
        bool result = value.IsNumber();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsNumber_WhenValueIsDecimal_ShouldReturnTrue()
    {
        // Arrange
        object value = 1.5m;

        // Act
        bool result = value.IsNumber();

        // Assert
        result.Should().BeTrue();
    }

#if NET10_0_OR_GREATER
    [Fact]
    public void IsNumber_WhenValueIsHalfOrInt128OnModernBuild_ShouldReturnTrue()
    {
        // Arrange
        object half = (Half)1;
        object int128 = (Int128)1;

        // Act
        bool halfResult = half.IsNumber();
        bool int128Result = int128.IsNumber();

        // Assert
        halfResult.Should().BeTrue();
        int128Result.Should().BeTrue();
    }
#endif

    [Theory]
    [InlineData("1")]
    [InlineData('1')]
    [InlineData(true)]
    [InlineData(DayOfWeek.Monday)]
    [InlineData(null)]
    public void IsNumber_WhenValueIsNotNumeric_ShouldReturnFalse(object? value)
    {
        // Act
        bool result = value.IsNumber();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ToJsonString_WhenObjectGiven_ShouldSerializeRuntimeType()
    {
        // Arrange
        object value = new { Name = "Ahmad", Age = 30 };

        // Act
        string result = value.ToJsonString();

        // Assert
        result.Should().Be("{\"Name\":\"Ahmad\",\"Age\":30}");
    }

    [Fact]
    public void ToJsonString_WhenOptionsGiven_ShouldUseThem()
    {
        // Arrange
        object value = new { Name = "Ahmad" };
        JsonSerializerOptions options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        // Act
        string result = value.ToJsonString(options);

        // Assert
        result.Should().Be("{\"name\":\"Ahmad\"}");
    }

    [Fact]
    public void ToJsonString_WhenObjectIsNull_ShouldReturnNullLiteral()
    {
        // Arrange
        object? value = null;

        // Act
        string result = value.ToJsonString();

        // Assert
        result.Should().Be("null");
    }
}
