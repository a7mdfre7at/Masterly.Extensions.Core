using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringCasingTests
{
    [Theory]
    [InlineData("getHTTPResponse_v2", new[] { "get", "HTTP", "Response", "v2" })]
    [InlineData("HTTPResponse", new[] { "HTTP", "Response" })]
    [InlineData("my_var name", new[] { "my", "var", "name" })]
    [InlineData("v2Beta", new[] { "v2", "Beta" })]
    [InlineData("already-kebab", new[] { "already", "kebab" })]
    [InlineData("Hello World", new[] { "Hello", "World" })]
    [InlineData("ABC", new[] { "ABC" })]
    [InlineData("a1b", new[] { "a1b" })]
    [InlineData("--a..b__", new[] { "a", "b" })]
    [InlineData("", new string[0])]
    [InlineData("   ", new string[0])]
    public void SplitWords_WhenCalled_ShouldSplitOnSeparatorsCaseChangesAndAcronyms(string input, string[] expected)
    {
        // Act
        string[] result = input.SplitWords();

        // Assert
        result.Should().Equal(expected);
    }

    [Fact]
    public void SplitWords_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string input = null!;

        // Act
        Action act = () => input.SplitWords();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData("HTTPResponse", "httpResponse")]
    [InlineData("my_var name", "myVarName")]
    [InlineData("v2Beta", "v2Beta")]
    [InlineData("already-kebab", "alreadyKebab")]
    [InlineData("HTTP response code", "httpResponseCode")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToCamelCase_WhenCalled_ShouldProduceCamelCase(string? input, string? expected)
    {
        // Act
        string? result = input.ToCamelCase();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("HTTPResponse", "HttpResponse")]
    [InlineData("my_var name", "MyVarName")]
    [InlineData("v2Beta", "V2Beta")]
    [InlineData("already-kebab", "AlreadyKebab")]
    [InlineData("http_response code", "HttpResponseCode")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToPascalCase_WhenCalled_ShouldProducePascalCase(string? input, string? expected)
    {
        // Act
        string? result = input.ToPascalCase();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("HTTPResponse", "http_response")]
    [InlineData("my_var name", "my_var_name")]
    [InlineData("v2Beta", "v2_beta")]
    [InlineData("already-kebab", "already_kebab")]
    [InlineData("ThisIsSampleSentence", "this_is_sample_sentence")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToSnakeCase_WhenCalled_ShouldProduceSnakeCase(string? input, string? expected)
    {
        // Act
        string? result = input.ToSnakeCase();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("HTTPResponse", "http-response")]
    [InlineData("my_var name", "my-var-name")]
    [InlineData("v2Beta", "v2-beta")]
    [InlineData("already-kebab", "already-kebab")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToKebabCase_WhenCalled_ShouldProduceKebabCase(string? input, string? expected)
    {
        // Act
        string? result = input.ToKebabCase();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToKebabCase_WhenInputStartsWithAcronym_ShouldSplitAcronymAsOneWord()
    {
        // Act
        string result = "HTMLParser".ToKebabCase();

        // Assert
        result.Should().Be("html-parser");
    }

    [Fact]
    public void ToKebabCase_WhenAcronymIsInTheMiddle_ShouldSplitAcronymAsOneWord()
    {
        // Act
        string result = "getHTTPResponse".ToKebabCase();

        // Assert
        result.Should().Be("get-http-response");
    }

    [Theory]
    [InlineData("HTTPResponse", "HTTP_RESPONSE")]
    [InlineData("my_var name", "MY_VAR_NAME")]
    [InlineData("v2Beta", "V2_BETA")]
    [InlineData("already-kebab", "ALREADY_KEBAB")]
    [InlineData("maxRetryCount", "MAX_RETRY_COUNT")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToConstantCase_WhenCalled_ShouldProduceConstantCase(string? input, string? expected)
    {
        // Act
        string? result = input.ToConstantCase();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("HTTPResponse", "Http-Response")]
    [InlineData("my_var name", "My-Var-Name")]
    [InlineData("v2Beta", "V2-Beta")]
    [InlineData("already-kebab", "Already-Kebab")]
    [InlineData("contentType", "Content-Type")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToTrainCase_WhenCalled_ShouldProduceTrainCase(string? input, string? expected)
    {
        // Act
        string? result = input.ToTrainCase();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("HTTPResponse", "Http Response")]
    [InlineData("my_var name", "My Var Name")]
    [InlineData("v2Beta", "V2 Beta")]
    [InlineData("already-kebab", "Already Kebab")]
    [InlineData("user_first_name", "User First Name")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToTitleCase_WhenCalled_ShouldProduceTitleCase(string? input, string? expected)
    {
        // Act
        string? result = input.ToTitleCase();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("HTTPResponse", "Http response")]
    [InlineData("my_var name", "My var name")]
    [InlineData("v2Beta", "V2 beta")]
    [InlineData("already-kebab", "Already kebab")]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public void ToSentenceCase_WhenCalled_ShouldProduceSentence(string? input, string? expected)
    {
        // Act
        string? result = input.ToSentenceCase();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToSentenceCase_WhenInputIsPascalCase_ShouldLowerAllButFirstWord()
    {
        // Act
        string result = "ThisIsSampleSentence".ToSentenceCase();

        // Assert
        result.Should().Be("This is sample sentence");
    }

    [Fact]
    public void ToCamelCase_WhenCurrentCultureIsTurkishAndInvariantRequested_ShouldUseInvariantRules()
    {
        // Arrange
        using CultureScope culture = new CultureScope("tr-TR");

        // Act
        string result = "ID".ToCamelCase();

        // Assert
        result.Should().Be("id");
    }

    [Fact]
    public void ToCamelCase_WhenCurrentCultureIsTurkishAndCurrentCultureRequested_ShouldUseTurkishRules()
    {
        // Arrange
        using CultureScope culture = new CultureScope("tr-TR");

        // Act
        string result = "ID".ToCamelCase(useCurrentCulture: true);

        // Assert
        result.Should().Be("ıd");
    }

#pragma warning disable CS0618 // The obsolete overload must keep working.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ToCamelCase_WhenObsoleteAbbreviationOverloadUsed_ShouldIgnoreFlagAndHandleAcronyms(
        bool handleAbbreviations)
    {
        // Act
        string result = "HTTPResponse".ToCamelCase(false, handleAbbreviations);

        // Assert
        result.Should().Be("httpResponse");
    }
#pragma warning restore CS0618

    [Theory]
    [InlineData("hello", "Hello")]
    [InlineData("hELLO", "HELLO")]
    [InlineData("1abc", "1abc")]
    [InlineData("", "")]
    public void FirstCharToUpper_WhenCalled_ShouldUpperCaseOnlyFirstCharacter(string input, string expected)
    {
        // Act
        string result = input.FirstCharToUpper();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void FirstCharToUpper_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string input = null!;

        // Act
        Action act = () => input.FirstCharToUpper();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("input");
    }
}
