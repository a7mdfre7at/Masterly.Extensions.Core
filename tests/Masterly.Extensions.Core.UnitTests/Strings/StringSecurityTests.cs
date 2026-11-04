using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringSecurityTests
{
    // RFC 4231, test case 2.
    private const string Rfc4231Key = "Jefe";
    private const string Rfc4231Data = "what do ya want for nothing?";
    private const string Rfc4231Mac = "5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843";

    [Fact]
    public void ToHmacSha256_WhenGivenTheRfc4231Vector_ShouldReturnTheKnownLowerCaseHex()
    {
        // Act
        string result = Rfc4231Data.ToHmacSha256(Rfc4231Key);

        // Assert
        result.Should().Be(Rfc4231Mac);
    }

    [Fact]
    public void ToHmacSha256_WhenPayloadIsEmpty_ShouldReturn64HexCharacters()
    {
        // Act
        string result = string.Empty.ToHmacSha256("secret");

        // Assert
        result.Should().HaveLength(64).And.MatchRegex("^[0-9a-f]+$");
    }

    [Fact]
    public void ToHmacSha256_WhenPayloadIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string payload = null!;

        // Act
        Action act = () => payload.ToHmacSha256("secret");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("payload");
    }

    [Fact]
    public void ToHmacSha256_WhenSecretIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "body".ToHmacSha256(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("secret");
    }

    [Theory]
    [InlineData(Rfc4231Mac)]
    [InlineData("5BDCC146BF60754E6A042426089575C75A003F089D2739839DEC58B964EC3843")]
    [InlineData("sha256=" + Rfc4231Mac)]
    [InlineData("SHA256=" + Rfc4231Mac)]
    [InlineData("  " + Rfc4231Mac + "  ")]
    [InlineData("W9zBRr9gdU5qBCQmCJV1x1oAPwidJzmDnexYuWTsOEM=")]
    public void VerifyHmacSha256_WhenSignatureMatches_ShouldReturnTrue(string signature)
    {
        // Act
        bool result = Rfc4231Data.VerifyHmacSha256(Rfc4231Key, signature);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3844")]
    [InlineData("5bdcc146bf60754e6a042426089575c7")]
    [InlineData("5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec384")]
    [InlineData("sha1=5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843")]
    [InlineData("not a signature")]
    [InlineData("zz")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void VerifyHmacSha256_WhenSignatureIsWrongOrMalformed_ShouldReturnFalse(string? signature)
    {
        // Act
        bool result = Rfc4231Data.VerifyHmacSha256(Rfc4231Key, signature);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyHmacSha256_WhenSecretIsDifferent_ShouldReturnFalse()
    {
        // Act
        bool result = Rfc4231Data.VerifyHmacSha256("Jeff", Rfc4231Mac);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyHmacSha256_WhenPayloadIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string payload = null!;

        // Act
        Action act = () => payload.VerifyHmacSha256("secret", Rfc4231Mac);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("payload");
    }

    [Fact]
    public void VerifyHmacSha256_WhenSecretIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "body".VerifyHmacSha256(null!, Rfc4231Mac);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("secret");
    }

    [Theory]
    [InlineData("ff00", new byte[] { 255, 0 })]
    [InlineData("FF00", new byte[] { 255, 0 })]
    [InlineData("aBcD", new byte[] { 0xAB, 0xCD })]
    [InlineData("", new byte[0])]
    public void FromHex_WhenTextIsHex_ShouldDecodeIt(string hex, byte[] expected)
    {
        // Act
        byte[] result = hex.FromHex();

        // Assert
        result.Should().Equal(expected);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("zz")]
    [InlineData("0g")]
    [InlineData("ff 00")]
    public void FromHex_WhenTextIsNotHex_ShouldThrowFormatException(string hex)
    {
        // Act
        Action act = () => hex.FromHex();

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void FromHex_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string hex = null!;

        // Act
        Action act = () => hex.FromHex();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("hex");
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("f", "Zg")]
    [InlineData("hello", "aGVsbG8")]
    [InlineData("??>", "Pz8-")]
    [InlineData("???", "Pz8_")]
    public void ToBase64Url_WhenTextIsGiven_ShouldEncodeItUrlSafelyWithoutPadding(string text, string expected)
    {
        // Act
        string result = text.ToBase64Url();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToBase64Url_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ToBase64Url();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Theory]
    [InlineData("Pz8-", "Pz8-")]
    [InlineData("Zg", "Zg==")]
    [InlineData("aGVsbG8", "aGVsbG8=")]
    public void FromBase64Url_WhenTextHasOrLacksPadding_ShouldDecodeIt(string unpadded, string padded)
    {
        // Act
        byte[] fromUnpadded = unpadded.FromBase64Url();
        byte[] fromPadded = padded.FromBase64Url();

        // Assert
        fromUnpadded.Should().Equal(fromPadded);
    }

    [Fact]
    public void FromBase64Url_WhenTextUsesTheUrlSafeCharacters_ShouldDecodeThem()
    {
        // Act
        byte[] result = "-_8".FromBase64Url();

        // Assert
        result.Should().Equal(0xFB, 0xFF);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("ab!c")]
    [InlineData("abcde")]
    [InlineData("+/8=")]
    [InlineData("+/8")]
    [InlineData("QQ ")]
    [InlineData(" QQ")]
    [InlineData("Q Q")]
    [InlineData("QQ\n")]
    [InlineData("Zg===")]
    [InlineData("==")]
    [InlineData("Zg==Zg")]
    [InlineData("Zm9v=")]
    public void FromBase64Url_WhenTextIsNotBase64Url_ShouldThrowFormatException(string text)
    {
        // Act
        Action act = () => text.FromBase64Url();

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void FromBase64Url_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.FromBase64Url();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("base64Url");
    }

    [Theory]
    [InlineData("user@example.com")]
    [InlineData("first.last@example.com")]
    [InlineData("first.middle.last@example.com")]
    [InlineData("user+tag@example.com")]
    [InlineData("user@mail.sub.example.co.uk")]
    [InlineData("John.Doe@Example.COM")]
    [InlineData("a_b-c@my-domain.io")]
    [InlineData("x@example.museum")]
    public void IsValidEmail_WhenAddressIsWellFormed_ShouldReturnTrue(string email)
    {
        // Act
        bool result = email.IsValidEmail();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("userexample.com")]
    [InlineData("user@@example.com")]
    [InlineData("user@ex@ample.com")]
    [InlineData("us er@example.com")]
    [InlineData("user@exa mple.com")]
    [InlineData(" user@example.com")]
    [InlineData(".user@example.com")]
    [InlineData("user.@example.com")]
    [InlineData("first..last@example.com")]
    [InlineData("user@localhost")]
    [InlineData("user@example.c")]
    [InlineData("user@-example.com")]
    [InlineData("user@example-.com")]
    [InlineData("user@example..com")]
    [InlineData("user@.example.com")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    [InlineData("John <john@example.com>")]
    [InlineData("user@example.com\n")]
    [InlineData("user@example.com\r\n")]
    [InlineData("user@example.com ")]
    [InlineData("user@example.com\nBcc: victim@example.com")]
    [InlineData("")]
    [InlineData(null)]
    public void IsValidEmail_WhenAddressIsMalformed_ShouldReturnFalse(string? email)
    {
        // Act
        bool result = email.IsValidEmail();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidEmail_WhenLocalPartIsLongerThan64Characters_ShouldReturnFalse()
    {
        // Arrange
        string email = $"a.{new string('b', 100)}@example.com";

        // Act
        bool result = email.IsValidEmail();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidEmail_WhenLocalPartIsExactly64Characters_ShouldReturnTrue()
    {
        // Arrange
        string email = $"{new string('a', 30)}.{new string('b', 33)}@example.com";

        // Act
        bool result = email.IsValidEmail();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsValidEmail_WhenLocalPartIs65CharactersInSeveralAtoms_ShouldReturnFalse()
    {
        // Arrange
        string email = $"{new string('a', 30)}.{new string('b', 34)}@example.com";

        // Act
        bool result = email.IsValidEmail();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidEmail_WhenAddressIsLongerThan254Characters_ShouldReturnFalse()
    {
        // Arrange
        string label = new string('b', 60);
        string email = $"{new string('a', 60)}@{label}.{label}.{label}.example.com";

        // Act
        bool result = email.IsValidEmail();

        // Assert
        email.Length.Should().BeGreaterThan(254);
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://example.com/path")]
    [InlineData("https://example.com:8443/path?q=1&r=2")]
    [InlineData("http://localhost:5000")]
    [InlineData("HTTPS://EXAMPLE.COM")]
    public void IsValidUrl_WhenTextIsAnAbsoluteHttpUrl_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("ftp://example.com/file")]
    [InlineData("/relative/path")]
    [InlineData("example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("mailto:user@example.com")]
    [InlineData("file:///c:/secret.txt")]
    [InlineData("http://")]
    [InlineData("  http://example.com  ")]
    [InlineData(" http://example.com")]
    [InlineData("http://example.com ")]
    [InlineData("\thttp://example.com")]
    [InlineData("http://example.com\n")]
    [InlineData("")]
    [InlineData(null)]
    public void IsValidUrl_WhenTextIsNotAnAbsoluteHttpUrl_ShouldReturnFalse(string? url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://example.com/\r\nSet-Cookie: x=1")]
    [InlineData("http://example.com/a\nb")]
    [InlineData("http://example.com/a\rb")]
    [InlineData("http://example.com/a b")]
    [InlineData("http://example.com/a\tb")]
    [InlineData("http://example.com/a\u0000b")]
    [InlineData("http://example.com/a\u007Fb")]
    [InlineData("http://example.com/a\u0085b")]
    [InlineData("http://example.com/a\u00A0b")]
    [InlineData("http://example.com/a\u2028b")]
    [InlineData("http://example.com?q=a b")]
    public void IsValidUrl_WhenTextContainsAControlOrWhiteSpaceCharacterInside_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://example.com\u200B")]
    [InlineData("http://example.com\uFEFF")]
    [InlineData("http://exa\u200Dmple.com/path")]
    [InlineData("http://example.com/\u202Eexe.txt")]
    [InlineData("http://example.com/a\u00ADb")]
    public void IsValidUrl_WhenTextContainsAnInvisibleFormatCharacter_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://example.com/a\U000E0041b")]
    [InlineData("http://exam\U000E0041ple.com/")]
    [InlineData("http://example.com/\U0001D173")]
    [InlineData("http://example.com/\U000E0001")]
    public void IsValidUrl_WhenTextContainsAFormatCharacterOutsideTheBmp_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    // The surrogates are built at run time: xUnit would turn a lone surrogate in InlineData text into U+FFFD.
    [Theory]
    [InlineData(0xD800)]
    [InlineData(0xDBFF)]
    [InlineData(0xDC00)]
    [InlineData(0xDFFF)]
    public void IsValidUrl_WhenTextContainsAnUnpairedSurrogate_ShouldReturnFalse(int codeUnit)
    {
        // Arrange
        string url = $"http://example.com/a{(char)codeUnit}b";

        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidUrl_WhenSurrogatesAreInTheWrongOrder_ShouldReturnFalse()
    {
        // Arrange
        string url = "http://example.com/\uDC00\uD800";

        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidUrl_WhenTextEndsWithALoneHighSurrogate_ShouldReturnFalse()
    {
        // Arrange
        string url = "http://example.com/\uD800";

        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://example.com/\U0001F600")]
    [InlineData("https://example.com/\U00020000")]
    public void IsValidUrl_WhenPathHasAVisibleCharacterOutsideTheBmp_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F")]
    [InlineData("https://example.com/\U0001F468‍\U0001F469‍\U0001F467")]
    [InlineData("http://می‌خواهم.ir/")]
    [InlineData("https://example.com/می‌خواهم")]
    [InlineData("http://क्‍ष.com/")]
    public void IsValidUrl_WhenTextUsesJoinersOrAnEmojiTagSequence_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("http://example.com/‮exe.txt")]
    [InlineData("http://example.com/a​b")]
    [InlineData("http://example.com/﻿a")]
    [InlineData("http://example.com/a⁠b")]
    [InlineData("http://example.com/a‎b")]
    [InlineData("http://example.com/a‏b")]
    [InlineData("http://example.com/a‪b")]
    [InlineData("http://example.com/a⁦b⁩")]
    [InlineData("http://example.com/\U0001F3F4\U000E0001")]
    public void IsValidUrl_WhenTextContainsAFormatCharacterOtherThanAJoiner_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062")]
    [InlineData("https://example.com/\U0001F3F4\U000E007F")]
    [InlineData("https://example.com/\U000E0067\U000E007F")]
    [InlineData("https://example.com/a\U000E0067\U000E007F")]
    public void IsValidUrl_WhenTagCharactersDoNotFormACompleteEmojiTagSequence_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062\U000E0073\U000E0063\U000E0074\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062\U000E0077\U000E006C\U000E0073\U000E007F")]
    [InlineData("https://example.com/?flag=\U0001F3F4\U000E0075\U000E0073\U000E0074\U000E0078\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0061\U000E0062\U000E0063\U000E0064"
        + "\U000E0065\U000E0031\U000E0032\U000E007F")]
    public void IsValidUrl_WhenPathHasAnEmojiSubdivisionFlag_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    // Each case hides text in tag characters (U+E0000 + the ASCII code), which renders as nothing.
    [Theory]
    [InlineData("https://example.com/©\U000E0068\U000E0069\U000E007F")]
    [InlineData("https://example.com/x°\U000E0073\U000E0065\U000E0063\U000E007F")]
    [InlineData("https://example.com/?q=®\U000E0064\U000E0072\U000E006F\U000E0070\U000E007F")]
    [InlineData("https://example.com/\U0001F600\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F")]
    [InlineData("https://example.com/a\U000E0068\U000E0069\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0047\U000E0042\U000E0045\U000E004E\U000E0047\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0061\U000E0020\U000E0062\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0021\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067"
        + "\U000E0078\U000E0079\U000E007A\U000E007F")]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067")]
    [InlineData("https://example.com/\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F\U000E007F")]
    public void IsValidUrl_WhenTagCharactersAreNotAnEmojiSubdivisionFlag_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://example.com/pay‍‍‍pal")]
    [InlineData("https://example.com/‍admin")]
    [InlineData("https://example.com/admin‍")]
    [InlineData("https://example.com/a‌b")]
    [InlineData("https://example.com/م‌‌م")]
    [InlineData("https://example.com/م‌a")]
    [InlineData("https://example.com/a‌م")]
    [InlineData("https://example.com/م‌")]
    [InlineData("‍https://example.com/")]
    [InlineData("https://example.com/?q=م‍")]
    public void IsValidUrl_WhenAJoinerIsNotBetweenTwoNonAsciiCharacters_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://us‌er@example.com/")]
    [InlineData("https://م‌م@example.com/")]
    [InlineData("https://user:م‍م@example.com/")]
    public void IsValidUrl_WhenUserInfoHasAJoiner_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://مم@example.com/")]
    [InlineData("https://example.com/م‌م@home")]
    [InlineData("https://example.com/?q=می‌خ#\U0001F468‍\U0001F469")]
    [InlineData("https://example.com/\U0001F3F3️‍\U0001F308")]
    [InlineData("https://example.com/\U0001F469\U0001F3FD‍\U0001F4BB")]
    public void IsValidUrl_WhenJoinersSitBetweenNonAsciiCharactersOutsideTheUserInfo_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    // A combining mark that is not a virama (such as the acute accent U+0301) does not allow a joiner in the host;
    // this also holds in globalization-invariant mode, where the platform does not check the IDNA rules.
    [Theory]
    [InlineData("http://exé‍mple.com/")]
    [InlineData("http://exé‌mple.com/")]
    [InlineData("http://x́‍é.com/")]
    [InlineData("http://مَ‍م.com/")]
    public void IsValidUrl_WhenHostJoinerFollowsACombiningMarkThatIsNotAVirama_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://क्‍ष.com/")]
    [InlineData("http://ক্‍ষ.com/")]
    [InlineData("http://க்‌ஷ.com/")]
    public void IsValidUrl_WhenHostJoinerFollowsAVirama_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("http://exa‌mple.com/")]
    [InlineData("http://a‍b.com/")]
    [InlineData("http://‌مثال.com/")]
    [InlineData("http://مثال‌.com/")]
    [InlineData("http://\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F.com/")]
    public void IsValidUrl_WhenHostHasAJoinerOutOfContextOrATagCharacter_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://bücher.de/")]
    [InlineData("https://例え.jp/パス")]
    [InlineData("http://مثال.إختبار/")]
    [InlineData("http://xn--bcher-kva.de/")]
    [InlineData("http://example.com/caf%C3%A9")]
    public void IsValidUrl_WhenUrlIsAnIdnOrHasPercentEncodedUnicode_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsValidUrl_WhenSpaceAndLineBreakArePercentEncoded_ShouldReturnTrue()
    {
        // Arrange
        string url = "http://example.com/a%20b?q=a%0D%0A";

        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("JO94CBJO0010000000000131000302")]
    [InlineData("JO94 CBJO 0010 0000 0000 0131 0003 02")]
    [InlineData("jo94cbjo0010000000000131000302")]
    [InlineData("GB82WEST12345698765432")]
    [InlineData("GB82 WEST 1234 5698 7654 32")]
    [InlineData("DE89370400440532013000")]
    public void IsValidIban_WhenChecksumIsCorrect_ShouldReturnTrue(string iban)
    {
        // Act
        bool result = iban.IsValidIban();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("GB82WEST12345698765433")]
    [InlineData("GB83WEST12345698765432")]
    [InlineData("DE89370400440532013001")]
    [InlineData("GB82WEST1234")]
    [InlineData("GBA2WEST12345698765432")]
    [InlineData("1282WEST12345698765432")]
    [InlineData("GB82WEST1234569876543!")]
    [InlineData("GB82-WEST-1234-5698-7654-32")]
    [InlineData("GB82WEST123456987654321234567890123")]
    [InlineData("GB48WEST1234569876543\u0660")]
    [InlineData("GB86WEST123456987654\uFF13\uFF12")]
    [InlineData("GB\u0668\u0662WEST12345698765432")]
    [InlineData("\uFF27\uFF2282WEST12345698765432")]
    [InlineData("")]
    [InlineData(null)]
    public void IsValidIban_WhenIbanIsInvalid_ShouldReturnFalse(string? iban)
    {
        // Act
        bool result = iban.IsValidIban();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("{\"name\":\"Ahmad\",\"tags\":[1,2]}")]
    [InlineData("[1, 2, 3]")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("\"s\"")]
    [InlineData("  { }  ")]
    public void IsValidJson_WhenTextIsValidJson_ShouldReturnTrue(string json)
    {
        // Act
        bool result = json.IsValidJson();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{'name':'Ahmad'}")]
    [InlineData("{\"a\":1,}")]
    [InlineData("hello")]
    [InlineData("1 2")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void IsValidJson_WhenTextIsNotValidJson_ShouldReturnFalse(string? json)
    {
        // Act
        bool result = json.IsValidJson();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidJson_WhenTextHasAnUnpairedSurrogate_ShouldReturnFalse()
    {
        // Arrange
        string json = "{\"name\":\"hi \uD83D\"}";

        // Act
        bool result = json.IsValidJson();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://ب‌َب.com/")]
    [InlineData("http://بَ‌ب.com/")]
    public void IsValidUrl_WhenHostJoinerSitsBetweenJoiningLettersWithACombiningMarkBetween_ShouldReturnTrue(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("http://ب‌١.com/")]
    [InlineData("http://ب‌َ/")]
    [InlineData("http://א‌א.com/")]
    public void IsValidUrl_WhenHostJoinerIsNotFollowedByAJoiningLetter_ShouldReturnFalse(string url)
    {
        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidUrl_WhenHostJoinersAreInContextButThePlatformRejectsTheLabel_ShouldReturnFalse()
    {
        // Arrange: the joiner follows a virama, but an IDNA label may not start with a combining mark (U+0301).
        string url = "http://́क्‍क.com/";

        // Act
        bool result = url.IsValidUrl();

        // Assert
        result.Should().BeFalse();
    }
}
