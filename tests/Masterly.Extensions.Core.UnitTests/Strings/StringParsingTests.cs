using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringParsingTests
{
    [Theory]
    [InlineData("1d 2h 30m", "1.02:30:00")]
    [InlineData("90s", "00:01:30")]
    [InlineData("500ms", "00:00:00.5")]
    [InlineData("1.5h", "01:30:00")]
    [InlineData("1.5 hours", "01:30:00")]
    [InlineData("2 weeks", "14.00:00:00")]
    [InlineData("1 week 1 day", "8.00:00:00")]
    [InlineData("1 day, 2 hours and 30 minutes", "1.02:30:00")]
    [InlineData("-5m", "-00:05:00")]
    [InlineData("1h30m", "01:30:00")]
    [InlineData("  3 MIN  ", "00:03:00")]
    [InlineData("2 hrs", "02:00:00")]
    [InlineData("10 sec 250 msec", "00:00:10.25")]
    [InlineData("0s", "00:00:00")]
    public void ToTimeSpan_WhenTextIsADuration_ShouldParseIt(string text, string expected)
    {
        // Act
        TimeSpan result = text.ToTimeSpan();

        // Assert
        result.ShouldBe(TimeSpan.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("5")]
    [InlineData("5 parsecs")]
    [InlineData("h")]
    [InlineData("1d x")]
    [InlineData("1..5h")]
    [InlineData("-")]
    public void ToTimeSpan_WhenTextIsNotADuration_ShouldThrowFormatException(string text)
    {
        // Act
        Action act = () => text.ToTimeSpan();

        // Assert
        Should.Throw<FormatException>(act);
    }

    [Fact]
    public void ToTimeSpan_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ToTimeSpan();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Theory]
    [InlineData("10 MB", 10_485_760L)]
    [InlineData("1.5GB", 1_610_612_736L)]
    [InlineData("512 bytes", 512L)]
    [InlineData("4 KiB", 4096L)]
    [InlineData("100", 100L)]
    [InlineData("1kb", 1024L)]
    [InlineData(" 2 TB ", 2_199_023_255_552L)]
    [InlineData("1.5 KB", 1536L)]
    [InlineData("0", 0L)]
    [InlineData("1 B", 1L)]
    [InlineData("7 EB", 8_070_450_532_247_928_832L)]
    public void ToByteCount_WhenTextIsASize_ShouldReturnTheNumberOfBytes(string text, long expected)
    {
        // Act
        long result = text.ToByteCount();

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("MB")]
    [InlineData("10 XB")]
    [InlineData("1,5 MB")]
    [InlineData("-1 MB")]
    [InlineData("1.5.2 MB")]
    [InlineData("10 M B")]
    [InlineData("\u0661\u0660 MB")]
    [InlineData("10 MB\nx")]
    public void ToByteCount_WhenTextIsNotASize_ShouldThrowFormatException(string text)
    {
        // Act
        Action act = () => text.ToByteCount();

        // Assert
        Should.Throw<FormatException>(act);
    }

    [Theory]
    [InlineData("9999999 EB")]
    [InlineData("8 EB")]
    public void ToByteCount_WhenSizeDoesNotFitInALong_ShouldThrowOverflowException(string text)
    {
        // Act
        Action act = () => text.ToByteCount();

        // Assert
        Should.Throw<OverflowException>(act);
    }

    [Fact]
    public void ToByteCount_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ToByteCount();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Fact]
    public void ExtractWith_WhenTextFitsTheTemplate_ShouldReturnTheValues()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "/users/7/orders/99".ExtractWith("/users/{id}/orders/{orderId}");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["id"] = "7", ["orderId"] = "99" }, ignoreOrder: true);
    }

    [Fact]
    public void ExtractWith_WhenTextDoesNotFitTheTemplate_ShouldReturnNull()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "/products/7".ExtractWith("/users/{id}");

        // Assert
        values.ShouldBeNull();
    }

    [Fact]
    public void ExtractWith_WhenLiteralCaseDiffers_ShouldReturnNull()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "/Users/7".ExtractWith("/users/{id}");

        // Assert
        values.ShouldBeNull();
    }

    [Fact]
    public void ExtractWith_WhenTemplateHasRegexCharacters_ShouldMatchThemLiterally()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "v1.2+(beta)".ExtractWith("v{major}.{minor}+(beta)");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["major"] = "1", ["minor"] = "2" }, ignoreOrder: true);
    }

    [Fact]
    public void ExtractWith_WhenTextHasAnotherCharacterWhereTheTemplateHasADot_ShouldReturnNull()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "v1x2+(beta)".ExtractWith("v{major}.{minor}+(beta)");

        // Assert
        values.ShouldBeNull();
    }

    [Fact]
    public void ExtractWith_WhenAValueContainsSlashes_ShouldCaptureThemUpToTheNextLiteral()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "files/docs/2024/report.pdf".ExtractWith("files/{path}.{ext}");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["path"] = "docs/2024/report", ["ext"] = "pdf" }, ignoreOrder: true);
    }

    [Fact]
    public void ExtractWith_WhenTemplateHasNoPlaceholdersAndMatches_ShouldReturnAnEmptyDictionary()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "health".ExtractWith("health");

        // Assert
        values.ShouldNotBeNull();
        values.ShouldBeEmpty();
    }

    [Fact]
    public void ExtractWith_WhenPlaceholderNameHasUnderscoresAndDigits_ShouldUseItAsTheKey()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "id=42".ExtractWith("id={_user_id2}");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["_user_id2"] = "42" }, ignoreOrder: true);
    }

    [Theory]
    [InlineData("/users/{1x}")]
    [InlineData("/users/{}")]
    [InlineData("/users/{a-b}")]
    [InlineData("/users/{id")]
    [InlineData("/users/{id}/{id}")]
    [InlineData("{id}{id}")]
    [InlineData("{a}{b}")]
    [InlineData("/users/{id}{name}")]
    [InlineData("/users/{id}/{\u0661}")]
    public void ExtractWith_WhenTemplateIsInvalid_ShouldThrowFormatException(string template)
    {
        // Act
        Action act = () => "/users/7".ExtractWith(template);

        // Assert
        Should.Throw<FormatException>(act);
    }

    [Fact]
    public void ExtractWith_WhenPlaceholdersAreAdjacent_ShouldThrowFormatExceptionNamingThem()
    {
        // Act
        Action act = () => "ab".ExtractWith("{a}{b}");

        // Assert
        Should.Throw<FormatException>(act).Message.ShouldMatchWildcard("*'{a}' and '{b}'*");
    }

    [Fact]
    public void ExtractWith_WhenTextEndsWithALineFeedAfterTheLastPlaceholder_ShouldKeepItInTheValue()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "/users/7\n".ExtractWith("/users/{id}");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["id"] = "7\n" }, ignoreOrder: true);
    }

    [Fact]
    public void ExtractWith_WhenTextEndsWithALineFeedAfterTheClosingLiteral_ShouldReturnNull()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "report.pdf\n".ExtractWith("{name}.pdf");

        // Assert
        values.ShouldBeNull();
    }

    [Fact]
    public void ExtractWith_WhenTheNextLiteralAppearsSeveralTimes_ShouldEndThePlaceholderAtTheFirstOne()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "files/a.b.txt".ExtractWith("files/{name}.{ext}");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["name"] = "a", ["ext"] = "b.txt" }, ignoreOrder: true);
    }

    [Fact]
    public void ExtractWith_WhenTemplateEndsWithALiteral_ShouldMatchItAtTheEndOfTheText()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "a.txt.txt".ExtractWith("{name}.txt");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["name"] = "a.txt" }, ignoreOrder: true);
    }

    [Fact]
    public void ExtractWith_WhenTemplateHasThreePlaceholdersAndAClosingLiteral_ShouldReturnEveryValue()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = "2024-01-05.log".ExtractWith("{y}-{m}-{d}.log");

        // Assert
        values.ShouldBe(new Dictionary<string, string> { ["y"] = "2024", ["m"] = "01", ["d"] = "05" }, ignoreOrder: true);
    }

    [Theory]
    [InlineData("/users/", "/users/{id}")]
    [InlineData("a--b", "{x}-{y}-{z}")]
    [InlineData(".txt", "{name}.txt")]
    [InlineData("aaa", "aa{x}aa")]
    [InlineData("healthy", "health")]
    [InlineData("", "{id}")]
    [InlineData("x", "")]
    public void ExtractWith_WhenAPlaceholderWouldBeEmptyOrTextIsLeftOver_ShouldReturnNull(string text, string template)
    {
        // Act
        IReadOnlyDictionary<string, string>? values = text.ExtractWith(template);

        // Assert
        values.ShouldBeNull();
    }

    [Fact]
    public void ExtractWith_WhenTextAndTemplateAreEmpty_ShouldReturnAnEmptyDictionary()
    {
        // Act
        IReadOnlyDictionary<string, string>? values = string.Empty.ExtractWith(string.Empty);

        // Assert
        values.ShouldNotBeNull();
        values.ShouldBeEmpty();
    }

    [Fact]
    public void ExtractWith_WhenHostileTextHasManySeparatorsButNoMatch_ShouldReturnNullWithoutTimingOut()
    {
        // Arrange
        string text = $"/files/{new string('/', 200_000)}!";

        // Act
        IReadOnlyDictionary<string, string>? values = text.ExtractWith("/files/{a}/{b}/{c}.txt");

        // Assert
        values.ShouldBeNull();
    }

    [Fact]
    public void ExtractWith_WhenHostileTextRepeatsTheSeparator_ShouldReturnNullWithoutTimingOut()
    {
        // Arrange
        string text = string.Concat(Enumerable.Repeat("1-", 100_000));

        // Act
        IReadOnlyDictionary<string, string>? values = text.ExtractWith("{y}-{m}-{d}.log");

        // Assert
        values.ShouldBeNull();
    }

    [Fact]
    public void ExtractWith_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ExtractWith("{id}");

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Fact]
    public void ExtractWith_WhenTemplateIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "7".ExtractWith(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("template");
    }

    [Fact]
    public void ExtractEmails_WhenTextHasSeveralAddresses_ShouldReturnThemInOrder()
    {
        // Arrange
        const string text = "Write to ann@example.com or bob.smith+tag@mail.example.org.";

        // Act
        IReadOnlyList<string> emails = text.ExtractEmails();

        // Assert
        emails.ShouldBe(new[] { "ann@example.com", "bob.smith+tag@mail.example.org" });
    }

    [Fact]
    public void ExtractEmails_WhenTextHasNoAddresses_ShouldReturnEmpty()
    {
        // Act
        IReadOnlyList<string> emails = "no mail here, just an @ sign".ExtractEmails();

        // Assert
        emails.ShouldBeEmpty();
    }

    [Fact]
    public void ExtractEmails_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ExtractEmails();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Fact]
    public void ExtractUrls_WhenTextHasSeveralUrls_ShouldReturnThemInOrderWithoutTrailingPunctuation()
    {
        // Arrange
        const string text = "See https://example.com/a?b=1. Also http://test.org/path, and (https://x.io/y)!";

        // Act
        IReadOnlyList<string> urls = text.ExtractUrls();

        // Assert
        urls.ShouldBe(new[] { "https://example.com/a?b=1", "http://test.org/path", "https://x.io/y" });
    }

    [Fact]
    public void ExtractUrls_WhenUrlEndsAQuestion_ShouldTrimEveryTrailingPunctuationMark()
    {
        // Act
        IReadOnlyList<string> urls = "Did you open https://example.com/docs?!".ExtractUrls();

        // Assert
        urls.ShouldBe(new[] { "https://example.com/docs" });
    }

    [Fact]
    public void ExtractUrls_WhenSchemeIsUpperCase_ShouldStillFindTheUrl()
    {
        // Act
        IReadOnlyList<string> urls = "Go to HTTPS://EXAMPLE.COM now".ExtractUrls();

        // Assert
        urls.ShouldBe(new[] { "HTTPS://EXAMPLE.COM" });
    }

    [Fact]
    public void ExtractUrls_WhenTextHasNoHttpUrls_ShouldReturnEmpty()
    {
        // Act
        IReadOnlyList<string> urls = "ftp://files.example.com and example.com".ExtractUrls();

        // Assert
        urls.ShouldBeEmpty();
    }

    [Fact]
    public void ExtractUrls_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ExtractUrls();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }
}
