using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

public sealed class UriExtensionsTests
{
    private static readonly Uri ApiBase = new Uri("https://api.example.com/v1/");

    /// <summary>A strongly-typed ID whose <c>ToString()</c> is written by hand.</summary>
    private readonly record struct OrderId(int Value)
    {
        public override string ToString()
        {
            return Value.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>A record that keeps the compiler-generated <c>ToString()</c>: <c>RecordId { Value = 42 }</c>.</summary>
    private sealed record RecordId(int Value);

    /// <summary>A class that inherits <c>ToString()</c> from <see cref="object"/>.</summary>
    private sealed class PlainClass
    {
    }

    /// <summary>A struct that inherits <c>ToString()</c> from <see cref="ValueType"/>.</summary>
    private struct PlainStruct
    {
    }

    /// <summary>A custom <see cref="IFormattable"/> value.</summary>
    private sealed class Sku : IFormattable
    {
        private readonly string _code;

        public Sku(string code)
        {
            _code = code;
        }

        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            return _code;
        }
    }

    /// <summary>A value that is not <see cref="IFormattable"/> and formats itself with the current culture.</summary>
    private sealed class CultureSensitiveValue
    {
        private readonly decimal _amount;

        public CultureSensitiveValue(decimal amount)
        {
            _amount = amount;
        }

        public override string ToString()
        {
            return _amount.ToString(CultureInfo.CurrentCulture);
        }
    }

    /// <summary>An exception of your own whose <c>ToString()</c> is hand-written; still not a path segment.</summary>
    private sealed class OrderNotFoundException : Exception
    {
        public override string ToString()
        {
            return "order-not-found";
        }
    }

    /// <summary>A strongly-typed ID that a source generator marked <c>[CompilerGenerated]</c>.</summary>
    [CompilerGenerated]
    private sealed class GeneratedId : IFormattable
    {
        private readonly int _value;

        public GeneratedId(int value)
        {
            _value = value;
        }

        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            return _value.ToString(format, formatProvider);
        }
    }

    /// <summary>Values whose <c>ToString()</c> is noise or sensitive text, so they are not path segments.</summary>
    public static TheoryData<object> NoiseSegments => new TheoryData<object>
    {
        new InvalidOperationException("boom"),
        new OrderNotFoundException(),
        typeof(int),
        // '!': string.Trim() always exists, so GetMethod cannot return null here.
        typeof(string).GetMethod(nameof(string.Trim), Type.EmptyTypes)!,
        new Action(() => { }),
        new Memory<int>(new[] { 1, 2, 3 }),
        new ReadOnlyMemory<char>(new[] { 'a' }),
        new Lazy<int>(() => 1),
        Task.CompletedTask,
        Task.FromResult(1),
        new StringBuilder("text"),
    };

    [Theory]
    [MemberData(nameof(NoiseSegments))]
    public void Append_WhenSegmentIsAnExceptionOrAFrameworkObjectWithNoisyText_ShouldThrowArgumentException(
        object segment)
    {
        // Act
        Action act = () => ApiBase.Append("items", segment);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentIsACompilerGeneratedFormattableType_ShouldUseItsInvariantText()
    {
        // Act
        Uri result = ApiBase.Append("orders", new GeneratedId(5));

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/orders/5");
    }

    [Fact]
    public void Append_WhenSegmentsAreAllowListedFrameworkTypes_ShouldUseTheirText()
    {
        // Arrange
        Version version = new Version(2, 0);
        IPAddress address = IPAddress.Parse("::1");
        Uri link = new Uri("https://x.io/a");

        // Act
        Uri result = ApiBase.Append(version, address, link);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/2.0/%3A%3A1/https%3A%2F%2Fx.io%2Fa");
    }

    [Fact]
    public void Append_WhenSegmentFormatsThroughItsOwnToString_ShouldUseTheCultureThatMethodUses()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        Uri result = ApiBase.Append(new CultureSensitiveValue(1.5m), 2.5m);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/1%2C5/2.5");
    }

    [Fact]
    public void Append_WhenSegmentsAreTextAndNumbers_ShouldJoinThemWithSlashes()
    {
        // Act
        Uri result = ApiBase.Append("users", 42, "orders");

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/users/42/orders");
    }

    [Fact]
    public void Append_WhenSegmentIsAGuid_ShouldUseItsStandardFormat()
    {
        // Arrange
        Guid id = new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301");

        // Act
        Uri result = ApiBase.Append("items", id);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/items/3f2504e0-4f89-11d3-9a0c-0305e82c3301");
    }

    [Theory]
    [InlineData("https://api.example.com/v1")]
    [InlineData("https://api.example.com/v1/")]
    [InlineData("https://api.example.com/v1//")]
    public void Append_WhenBaseHasOrLacksATrailingSlash_ShouldProduceASingleSlash(string baseUrl)
    {
        // Act
        Uri result = new Uri(baseUrl).Append("users");

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/users");
    }

    [Fact]
    public void Append_WhenBaseIsTheRoot_ShouldAppendToTheRoot()
    {
        // Act
        Uri result = new Uri("https://example.com").Append("health");

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/health");
    }

    [Fact]
    public void Append_WhenSegmentContainsASlash_ShouldEncodeItAsOneSegment()
    {
        // Act
        Uri result = ApiBase.Append("files", "a/b");

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/files/a%2Fb");
        result.Segments.Count().ShouldBe(4);
    }

    [Fact]
    public void Append_WhenSegmentTriesToClimbThePath_ShouldStayInsideTheBasePath()
    {
        // Act
        Uri result = ApiBase.Append("files", "../admin");

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/files/..%2Fadmin");
        result.AbsolutePath.ShouldStartWith("/v1/files/", Case.Sensitive);
    }

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    public void Append_WhenSegmentIsADotSegment_ShouldThrowInsteadOfClimbingOutOfTheBasePath(string segment)
    {
        // Act
        Action act = () => ApiBase.Append("users", segment, "admin");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentHasSpacesAndSymbols_ShouldPercentEncodeThem()
    {
        // Act
        Uri result = ApiBase.Append("search", "c# tips?");

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/search/c%23%20tips%3F");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Append_WhenASegmentIsNullEmptyOrWhitespace_ShouldThrowInsteadOfChangingTheResource(string? userId)
    {
        // Act
        Action act = () => ApiBase.Append("users", userId, "orders");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentIsAnIntArray_ShouldAddOneSegmentPerItem()
    {
        // Arrange
        int[] ids = new[] { 1, 2 };

        // Act
        Uri result = ApiBase.Append("users", ids, "orders");

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/users/1/2/orders");
    }

    [Fact]
    public void Append_WhenSegmentIsAList_ShouldEncodeEachItemAsItsOwnSegment()
    {
        // Arrange
        List<string> parts = new List<string> { "a b", "c/d" };

        // Act
        Uri result = ApiBase.Append(parts);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/a%20b/c%2Fd");
    }

    [Fact]
    public void Append_WhenCollectionSegmentIsEmpty_ShouldThrowArgumentException()
    {
        // Arrange
        List<string> parts = new List<string>();

        // Act
        Action act = () => ApiBase.Append("users", parts);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenCollectionSegmentContainsANullItem_ShouldThrowArgumentException()
    {
        // Arrange
        List<string?> parts = new List<string?> { "users", null };

        // Act
        Action act = () => ApiBase.Append(parts);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenCollectionSegmentContainsADotSegment_ShouldThrowArgumentException()
    {
        // Arrange
        List<string> parts = new List<string> { "users", ".." };

        // Act
        Action act = () => ApiBase.Append(parts);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenCollectionSegmentContainsACollection_ShouldThrowArgumentException()
    {
        // Arrange
        List<int[]> parts = new List<int[]> { new[] { 1, 2 } };

        // Act
        Action act = () => ApiBase.Append(parts);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenUrlHasAQueryAndFragment_ShouldKeepThem()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/api?key=1#top");

        // Act
        Uri result = uri.Append("items", 7);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/api/items/7?key=1#top");
    }

    [Fact]
    public void Append_WhenUrlHasAPort_ShouldKeepIt()
    {
        // Act
        Uri result = new Uri("http://localhost:5000/api").Append("users");

        // Assert
        result.AbsoluteUri.ShouldBe("http://localhost:5000/api/users");
    }

    [Fact]
    public void Append_WhenUrlIsRelative_ShouldThrowArgumentException()
    {
        // Arrange
        Uri relative = new Uri("/api", UriKind.Relative);

        // Act
        Action act = () => relative.Append("users");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("uri");
    }

    [Fact]
    public void Append_WhenUrlIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Uri uri = null!;

        // Act
        Action act = () => uri.Append("users");

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("uri");
    }

    [Fact]
    public void Append_WhenSegmentsArrayIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object?[] segments = null!;

        // Act
        Action act = () => ApiBase.Append(segments);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenNoSegmentsAreGiven_ShouldReturnTheUriUnchanged()
    {
        // Arrange
        Uri uri = new Uri("https://api.example.com/api");

        // Act
        Uri result = uri.Append();

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/api");
    }

    [Fact]
    public void Append_WhenSegmentsArrayIsEmpty_ShouldNotAddATrailingSlash()
    {
        // Arrange
        Uri uri = new Uri("https://api.example.com/api?key=1");
        object?[] segments = Array.Empty<object?>();

        // Act
        Uri result = uri.Append(segments);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/api?key=1");
    }

    [Fact]
    public void Append_WhenNoSegmentsAreGivenAndUrlIsRelative_ShouldStillThrowArgumentException()
    {
        // Arrange
        Uri relative = new Uri("/api", UriKind.Relative);

        // Act
        Action act = () => relative.Append();

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("uri");
    }

    [Fact]
    public void Append_WhenSegmentIsADictionary_ShouldThrowArgumentException()
    {
        // Arrange
        Dictionary<string, int> segments = new Dictionary<string, int> { ["a"] = 1 };

        // Act
        Action act = () => ApiBase.Append(segments);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentIsAKeyValuePair_ShouldThrowArgumentException()
    {
        // Arrange
        KeyValuePair<string, int> segment = new KeyValuePair<string, int>("a", 1);

        // Act
        Action act = () => ApiBase.Append("users", segment);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentIsAnObject_ShouldThrowArgumentException()
    {
        // Arrange
        object segment = new { Id = 1 };

        // Act
        Action act = () => ApiBase.Append("users", segment);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenCollectionSegmentContainsAnObject_ShouldThrowArgumentException()
    {
        // Arrange
        List<object> parts = new List<object> { "users", new KeyValuePair<string, int>("a", 1) };

        // Act
        Action act = () => ApiBase.Append(parts);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentsAreSimpleValuesOfManyTypes_ShouldAcceptThem()
    {
        // Arrange
        Guid id = new Guid("6f9619ff-8b86-d011-b42d-00c04fc964ff");

        // Act
        Uri result = ApiBase.Append(DayOfWeek.Monday, 'x', 1.5m, true, id);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/Monday/x/1.5/true/6f9619ff-8b86-d011-b42d-00c04fc964ff");
    }

    [Fact]
    public void Append_WhenSegmentsAreFormattableValues_ShouldUseTheirInvariantText()
    {
        // Arrange
        BigInteger big = BigInteger.Parse("123456789012345678901234567890", CultureInfo.InvariantCulture);
        Version version = new Version(1, 2, 3);

        // Act
        Uri result = ApiBase.Append(big, version, new Sku("AB-1"));

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/123456789012345678901234567890/1.2.3/AB-1");
    }

    [Fact]
    public void Append_WhenSegmentIsAnIpAddress_ShouldUseItsToStringOverride()
    {
        // Arrange
        IPAddress address = IPAddress.Parse("10.0.0.1");

        // Act
        Uri result = ApiBase.Append("hosts", address);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/hosts/10.0.0.1");
    }

    [Fact]
    public void Append_WhenSegmentIsAStronglyTypedIdWithItsOwnToString_ShouldUseIt()
    {
        // Arrange
        OrderId orderId = new OrderId(42);

        // Act
        Uri result = ApiBase.Append("orders", orderId, new[] { new OrderId(7) });

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/orders/42/7");
    }

    [Fact]
    public void Append_WhenSegmentIsARecordWithTheCompilerGeneratedToString_ShouldThrowArgumentException()
    {
        // Arrange
        RecordId recordId = new RecordId(42);

        // Act
        Action act = () => ApiBase.Append("orders", recordId);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentIsADictionaryEntry_ShouldThrowArgumentException()
    {
        // Arrange
        DictionaryEntry segment = new DictionaryEntry("a", 1);

        // Act
        Action act = () => ApiBase.Append("users", segment);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentIsATuple_ShouldThrowArgumentException()
    {
        // Arrange
        (string, int) segment = ("a", 1);

        // Act
        Action act = () => ApiBase.Append("users", segment);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentClassInheritsToStringFromObject_ShouldThrowArgumentException()
    {
        // Arrange
        PlainClass segment = new PlainClass();

        // Act
        Action act = () => ApiBase.Append("users", segment);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void Append_WhenSegmentStructInheritsToStringFromValueType_ShouldThrowArgumentException()
    {
        // Arrange
        PlainStruct segment = new PlainStruct();

        // Act
        Action act = () => ApiBase.Append("users", segment);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("segments");
    }

    [Fact]
    public void WithQuery_WhenDictionaryValueIsNotFormattable_ShouldUseItsToStringInTheCurrentCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");
        Uri uri = new Uri("https://example.com/search");
        Dictionary<string, object?> parameters = new Dictionary<string, object?>
        {
            ["amount"] = new CultureSensitiveValue(1.5m),
            ["price"] = 2.5m,
        };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.Query.ShouldBe("?amount=1%2C5&price=2.5");
    }

    [Fact]
    public void WithQuery_WhenParametersAreAnAnonymousObject_ShouldEncodeTheValues()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/search");
        object parameters = new { q = "c# tips", page = 2 };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/search?q=c%23%20tips&page=2");
    }

    [Fact]
    public void WithQuery_WhenParametersAreADictionary_ShouldSkipNullValues()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/search");
        Dictionary<string, object?> parameters = new Dictionary<string, object?>
        {
            ["q"] = "shoes",
            ["color"] = null,
            ["size"] = 42,
        };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/search?q=shoes&size=42");
    }

    [Fact]
    public void WithQuery_WhenObjectHasNullProperties_ShouldSkipThem()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/search");
        object parameters = new { q = "shoes", color = (string?)null };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/search?q=shoes");
    }

    [Fact]
    public void WithQuery_WhenUrlAlreadyHasAQuery_ShouldKeepItAndAddTheNewParameters()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/search?lang=en");
        object parameters = new { page = 3 };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/search?lang=en&page=3");
    }

    [Fact]
    public void WithQuery_WhenUrlAlreadyHasTheParameter_ShouldReplaceAllItsValues()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/users?page=1&q=a&page=3");
        object parameters = new { page = 2 };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/users?q=a&page=2");
    }

    [Fact]
    public void WithQuery_WhenExistingNameDiffersOnlyInCase_ShouldKeepIt()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/users?Page=1");
        object parameters = new { page = 2 };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/users?Page=1&page=2");
    }

    [Fact]
    public void WithQuery_WhenExistingNameIsEncodedDifferently_ShouldStillReplaceIt()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/users?first+name=a&b=1");
        Dictionary<string, object?> parameters = new Dictionary<string, object?> { ["first name"] = "z" };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/users?b=1&first%20name=z");
    }

    [Fact]
    public void WithQuery_WhenNewValueIsNull_ShouldKeepTheExistingParameter()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/users?page=1");
        object parameters = new { page = (int?)null };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/users?page=1");
    }

    [Fact]
    public void WithQuery_WhenParametersAreADictionaryOfStrings_ShouldUseItsEntries()
    {
        // Arrange
        Uri uri = new Uri("https://api.example.com/v1/users/");
        Dictionary<string, string> parameters = new Dictionary<string, string> { ["q"] = "x", ["page"] = "2" };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://api.example.com/v1/users/?q=x&page=2");
    }

    [Fact]
    public void WithQuery_WhenParametersAreAHashtable_ShouldUseItsEntries()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/search");
        Hashtable parameters = new Hashtable { ["size"] = 42 };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/search?size=42");
    }

    [Fact]
    public void WithQuery_WhenParametersAreKeyValuePairs_ShouldWriteEveryPairAndReplaceTheExistingKey()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/items?tag=old&a=1");
        List<KeyValuePair<string, int>> parameters = new List<KeyValuePair<string, int>>
        {
            new KeyValuePair<string, int>("tag", 1),
            new KeyValuePair<string, int>("tag", 2),
        };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/items?a=1&tag=1&tag=2");
    }

    [Fact]
    public void WithQuery_WhenParametersAreAReadOnlyDictionaryOfArrays_ShouldRepeatTheKey()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/items");
        IReadOnlyDictionary<string, int[]> parameters = new Dictionary<string, int[]> { ["ids"] = new[] { 1, 2 } };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/items?ids=1&ids=2");
    }

    [Theory]
    [InlineData("status=open")]
    [InlineData(5)]
    [InlineData(true)]
    public void WithQuery_WhenParametersAreASimpleValue_ShouldThrowArgumentException(object parameters)
    {
        // Arrange
        Uri uri = new Uri("https://example.com/users?page=1");

        // Act
        Action act = () => uri.WithQuery(parameters);

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("parameters"),
            thrown => thrown.Message.ShouldMatchWildcard("*UriBuilder.Query*"));
    }

    [Fact]
    public void WithQuery_WhenParametersAreAPlainList_ShouldThrowArgumentException()
    {
        // Arrange
        List<int> parameters = new List<int> { 1, 2 };

        // Act
        Action act = () => ApiBase.WithQuery(parameters);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("parameters");
    }

    [Fact]
    public void WithQuery_WhenDictionaryValueContainsANestedCollection_ShouldThrowArgumentException()
    {
        // Arrange
        Dictionary<string, object?> parameters = new Dictionary<string, object?>
        {
            ["n"] = new List<int[]> { new[] { 1, 2 } },
        };

        // Act
        Action act = () => ApiBase.WithQuery(parameters);

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("parameters"),
            thrown => thrown.Message.ShouldMatchWildcard("*'n'*"));
    }

    [Fact]
    public void WithQuery_WhenValuesAreDateOnlyAndTimeOnly_ShouldUseIso8601()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/slots");
        object parameters = new { day = new DateOnly(2026, 11, 4), at = new TimeOnly(14, 30, 45) };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/slots?day=2026-11-04&at=14%3A30%3A45");
    }

    [Fact]
    public void WithQuery_WhenUrlHasAFragment_ShouldKeepIt()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/docs#intro");
        object parameters = new { v = 2 };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/docs?v=2#intro");
    }

    [Fact]
    public void WithQuery_WhenValueIsAnArray_ShouldRepeatTheKey()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/items");
        object parameters = new { ids = new[] { 1, 2, 3 } };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/items?ids=1&ids=2&ids=3");
    }

    [Fact]
    public void WithQuery_WhenDictionaryValueIsAnArray_ShouldRepeatTheKey()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/items");
        Dictionary<string, object?> parameters = new Dictionary<string, object?> { ["ids"] = new[] { 1, 2 } };

        // Act
        Uri result = uri.WithQuery(parameters);

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/items?ids=1&ids=2");
    }

    [Fact]
    public void WithQuery_WhenObjectHasNoProperties_ShouldLeaveTheUrlUnchanged()
    {
        // Arrange
        Uri uri = new Uri("https://example.com/items?a=1");

        // Act
        Uri result = uri.WithQuery(new object());

        // Assert
        result.AbsoluteUri.ShouldBe("https://example.com/items?a=1");
    }

    [Fact]
    public void WithQuery_WhenUrlIsRelative_ShouldThrowArgumentException()
    {
        // Arrange
        Uri relative = new Uri("search", UriKind.Relative);

        // Act
        Action act = () => relative.WithQuery(new { q = "x" });

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("uri");
    }

    [Fact]
    public void WithQuery_WhenUrlIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Uri uri = null!;

        // Act
        Action act = () => uri.WithQuery(new { q = "x" });

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("uri");
    }

    [Fact]
    public void WithQuery_WhenParametersAreNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => ApiBase.WithQuery(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("parameters");
    }
}
