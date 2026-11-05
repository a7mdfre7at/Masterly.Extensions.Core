using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class NameValueCollectionExtensionsTests
{
    [Fact]
    public void ToQueryString_WhenKeyHasSeveralValues_ShouldRepeatKey()
    {
        // Arrange
        NameValueCollection collection = new NameValueCollection
        {
            { "a", "1" },
            { "a", "2" },
            { "b", "3" },
        };

        // Act
        string result = collection.ToQueryString();

        // Assert
        result.ShouldBe("a=1&a=2&b=3");
    }

    [Fact]
    public void ToQueryString_WhenKeysAndValuesHaveReservedCharacters_ShouldPercentEncode()
    {
        // Arrange
        NameValueCollection collection = new NameValueCollection { { "my key", "x&y=z" } };

        // Act
        string result = collection.ToQueryString();

        // Assert
        result.ShouldBe("my%20key=x%26y%3Dz");
    }

    [Fact]
    public void ToQueryString_WhenValueIsNull_ShouldWriteEmptyValue()
    {
        // Arrange
        NameValueCollection collection = new NameValueCollection { { "k", null } };

        // Act
        string result = collection.ToQueryString();

        // Assert
        result.ShouldBe("k=");
    }

    [Fact]
    public void ToQueryString_WhenCollectionIsEmpty_ShouldReturnEmptyString()
    {
        // Act
        string result = new NameValueCollection().ToQueryString();

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void ToQueryString_WhenCollectionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        NameValueCollection collection = null!;

        // Act
        Action act = () => collection.ToQueryString();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("collection");
    }

    [Fact]
    public void ToQueryString_WhenPairsComeFromDictionary_ShouldEncodeAndKeepNullAsEmpty()
    {
        // Arrange
        Dictionary<string, string?> pairs = new Dictionary<string, string?>
        {
            ["name"] = "John Doe",
            ["empty"] = null,
            ["q"] = "a+b",
        };

        // Act
        string result = pairs.ToQueryString();

        // Assert
        result.ShouldBe("name=John%20Doe&empty=&q=a%2Bb");
    }

    [Fact]
    public void ToQueryString_WhenPairsRepeatKeys_ShouldKeepEveryPair()
    {
        // Arrange
        List<KeyValuePair<string, string?>> pairs = new List<KeyValuePair<string, string?>>
        {
            new KeyValuePair<string, string?>("id", "1"),
            new KeyValuePair<string, string?>("id", "2"),
        };

        // Act
        string result = pairs.ToQueryString();

        // Assert
        result.ShouldBe("id=1&id=2");
    }

    [Fact]
    public void ToQueryString_WhenPairsAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<KeyValuePair<string, string?>> pairs = null!;

        // Act
        Action act = () => pairs.ToQueryString();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("collection");
    }
}
