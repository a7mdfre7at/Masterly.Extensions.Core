using System;
using System.IO;
using System.Text;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

internal sealed class JsonPerson
{
    public string Name { get; set; } = string.Empty;

    public int Age { get; set; }
}

public sealed class StringConversionTests
{
    [Theory]
    [InlineData("Monday", DayOfWeek.Monday)]
    [InlineData("1", DayOfWeek.Monday)]
    [InlineData("Saturday", DayOfWeek.Saturday)]
    public void ToEnum_WhenValueIsNameOrNumber_ShouldParse(string value, DayOfWeek expected)
    {
        // Act
        DayOfWeek result = value.ToEnum<DayOfWeek>();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void ToEnum_WhenCaseDiffersAndCaseSensitive_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => "monday".ToEnum<DayOfWeek>();

        // Assert
        Should.Throw<ArgumentException>(act);
    }

    [Fact]
    public void ToEnum_WhenCaseDiffersAndIgnoreCase_ShouldParse()
    {
        // Act
        DayOfWeek result = "monday".ToEnum<DayOfWeek>(ignoreCase: true);

        // Assert
        result.ShouldBe(DayOfWeek.Monday);
    }

    [Fact]
    public void ToEnum_WhenValueIsNotAMember_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => "Funday".ToEnum<DayOfWeek>(ignoreCase: true);

        // Assert
        Should.Throw<ArgumentException>(act);
    }

    [Fact]
    public void ToEnum_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string value = null!;

        // Act
        Action act = () => value.ToEnum<DayOfWeek>();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("value");
    }

    [Theory]
    [InlineData("abc", "900150983CD24FB0D6963F7D28E17F72")]
    [InlineData("", "D41D8CD98F00B204E9800998ECF8427E")]
    public void ToMd5_WhenCalled_ShouldReturnUpperCaseHexDigest(string input, string expected)
    {
        // Act
        string result = input.ToMd5();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void ToMd5_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string input = null!;

        // Act
        Action act = () => input.ToMd5();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("str");
    }

    [Theory]
    [InlineData("abc", "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")]
    [InlineData("", "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855")]
    public void ToSha256_WhenCalled_ShouldReturnUpperCaseHexDigest(string input, string expected)
    {
        // Act
        string result = input.ToSha256();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void ToSha256_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string input = null!;

        // Act
        Action act = () => input.ToSha256();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("str");
    }

    [Fact]
    public void GetBytes_WhenNoEncodingGiven_ShouldUseUtf8()
    {
        // Act
        byte[] result = "é".GetBytes();

        // Assert
        result.ShouldBe(new byte[] { 0xC3, 0xA9 });
    }

    [Fact]
    public void GetBytes_WhenEncodingGiven_ShouldUseIt()
    {
        // Act
        byte[] result = "A".GetBytes(Encoding.Unicode);

        // Assert
        result.ShouldBe(new byte[] { 0x41, 0x00 });
    }

    [Fact]
    public void GetBytes_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string input = null!;

        // Act
        Action act = () => input.GetBytes();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("str");
    }

    [Fact]
    public void GetBytes_WhenEncodingIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".GetBytes(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("encoding");
    }

    [Fact]
    public void FromJson_WhenJsonIsValid_ShouldDeserialize()
    {
        // Arrange
        string json = "{\"Name\":\"Ahmad\",\"Age\":30}";

        // Act
        JsonPerson? result = json.FromJson<JsonPerson>();

        // Assert
        result.ShouldNotBeNull();
        result!.Name.ShouldBe("Ahmad");
        result.Age.ShouldBe(30);
    }

    [Fact]
    public void FromJson_WhenOptionsGiven_ShouldUseThem()
    {
        // Arrange
        string json = "{\"name\":\"Ahmad\",\"age\":30}";
        JsonSerializerOptions options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // Act
        JsonPerson? result = json.FromJson<JsonPerson>(options);

        // Assert
        result!.Name.ShouldBe("Ahmad");
        result.Age.ShouldBe(30);
    }

    [Fact]
    public void FromJson_WhenJsonIsNullLiteral_ShouldReturnNull()
    {
        // Act
        JsonPerson? result = "null".FromJson<JsonPerson>();

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void FromJson_WhenJsonIsInvalid_ShouldThrowJsonException()
    {
        // Act
        Action act = () => "{not json".FromJson<JsonPerson>();

        // Assert
        Should.Throw<JsonException>(act);
    }

    [Fact]
    public void FromJson_WhenJsonIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string json = null!;

        // Act
        Action act = () => json.FromJson<JsonPerson>();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("json");
    }

    [Fact]
    public void FromJson_WhenRoundTrippedWithToJsonString_ShouldRestoreValues()
    {
        // Arrange
        JsonPerson original = new JsonPerson { Name = "Ahmad", Age = 30 };

        // Act
        JsonPerson? result = original.ToJsonString().FromJson<JsonPerson>();

        // Assert
        result.ShouldBeEquivalentTo(original);
    }

    [Theory]
    [InlineData("Crème brûlée", "Creme brulee")]
    [InlineData("Héllo Wörld", "Hello World")]
    [InlineData("مَرْحَبًا", "مرحبا")]
    [InlineData("plain", "plain")]
    [InlineData("", "")]
    public void RemoveDiacritics_WhenCalled_ShouldRemoveCombiningMarks(string input, string expected)
    {
        // Act
        string result = input.RemoveDiacritics();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void RemoveDiacritics_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string input = null!;

        // Act
        Action act = () => input.RemoveDiacritics();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("str");
    }

    [Theory]
    [InlineData("Héllo, Wörld! 2024", "hello-world-2024")]
    [InlineData("  --Hello--World--  ", "hello-world")]
    [InlineData("Already-a-slug", "already-a-slug")]
    [InlineData("C# & .NET", "c-net")]
    [InlineData("!!!", "")]
    [InlineData("", "")]
    public void ToSlug_WhenCalled_ShouldBuildLowerCaseHyphenatedSlug(string input, string expected)
    {
        // Act
        string result = input.ToSlug();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void ToSlug_WhenTextIsArabic_ShouldKeepLetters()
    {
        // Arrange
        string input = "مرحبا بالعالم";

        // Act
        string result = input.ToSlug();

        // Assert
        result.ShouldBe("مرحبا-بالعالم");
    }

    [Theory]
    [InlineData("hello world", 6, "hello")]
    [InlineData("hello world", 7, "hello-w")]
    [InlineData("hello world", 5, "hello")]
    [InlineData("hello world", 50, "hello-world")]
    [InlineData("a b c", 2, "a")]
    public void ToSlug_WhenMaxLengthGiven_ShouldCutWithoutTrailingSeparator(string input, int maxLength, string expected)
    {
        // Act
        string result = input.ToSlug(maxLength);

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToSlug_WhenMaxLengthIsNotPositive_ShouldThrowArgumentOutOfRangeException(int maxLength)
    {
        // Act
        Action act = () => "hello".ToSlug(maxLength);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxLength");
    }

    [Fact]
    public void ToSlug_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string input = null!;

        // Act
        Action act = () => input.ToSlug();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("str");
    }

    [Theory]
    [InlineData("Hello", "SGVsbG8=")]
    [InlineData("", "")]
    [InlineData("héllo", "aMOpbGxv")]
    public void ToBase64_WhenCalled_ShouldEncodeUtf8Bytes(string text, string expected)
    {
        // Act
        string result = text.ToBase64();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void ToBase64_WhenEncodingIsGiven_ShouldUseIt()
    {
        // Act
        string result = "Hi".ToBase64(Encoding.Unicode);

        // Assert
        result.ShouldBe(Convert.ToBase64String(Encoding.Unicode.GetBytes("Hi")));
    }

    [Fact]
    public void ToBase64_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ToBase64();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Fact]
    public void ToBase64_WhenEncodingIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".ToBase64(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("encoding");
    }

    [Theory]
    [InlineData("SGVsbG8=", "Hello")]
    [InlineData("", "")]
    [InlineData("aMOpbGxv", "héllo")]
    public void FromBase64_WhenCalled_ShouldDecodeToUtf8Text(string base64, string expected)
    {
        // Act
        string result = base64.FromBase64();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void FromBase64_WhenEncodingIsGiven_ShouldUseIt()
    {
        // Arrange
        string base64 = "Hi".ToBase64(Encoding.Unicode);

        // Act
        string result = base64.FromBase64(Encoding.Unicode);

        // Assert
        result.ShouldBe("Hi");
    }

    [Fact]
    public void FromBase64_WhenTextIsNotBase64_ShouldThrowFormatException()
    {
        // Act
        Action act = () => "not base64!".FromBase64();

        // Assert
        Should.Throw<FormatException>(act);
    }

    [Fact]
    public void FromBase64_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string base64 = null!;

        // Act
        Action act = () => base64.FromBase64();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("base64");
    }

    [Fact]
    public void ToStream_WhenCalled_ShouldReturnReadableStreamAtStart()
    {
        // Act
        using Stream stream = "héllo".ToStream();

        // Assert
        stream.Position.ShouldBe(0);
        stream.CanRead.ShouldBeTrue();
        using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
        reader.ReadToEnd().ShouldBe("héllo");
    }

    [Fact]
    public void ToStream_WhenEncodingIsGiven_ShouldUseIt()
    {
        // Act
        using Stream stream = "Hi".ToStream(Encoding.Unicode);

        // Assert
        stream.Length.ShouldBe(Encoding.Unicode.GetByteCount("Hi"));
    }

    [Fact]
    public void ToStream_WhenTextIsEmpty_ShouldReturnEmptyStream()
    {
        // Act
        using Stream stream = string.Empty.ToStream();

        // Assert
        stream.Length.ShouldBe(0);
    }

    [Fact]
    public void ToStream_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ToStream();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }
}
