using System;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

public sealed class ByteArrayExtensionsTests
{
    [Theory]
    [InlineData(new byte[] { 255, 0 }, "ff00")]
    [InlineData(new byte[] { 0x01, 0xAB, 0x7F }, "01ab7f")]
    [InlineData(new byte[0], "")]
    public void ToHex_WhenBytesAreGiven_ShouldEncodeThemAsLowerCaseHex(byte[] bytes, string expected)
    {
        // Act
        string result = bytes.ToHex();

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 0 })]
    [InlineData(new byte[] { 0, 1, 2, 3, 250, 251, 252, 253, 254, 255 })]
    public void ToHex_WhenDecodedAgain_ShouldRoundTrip(byte[] bytes)
    {
        // Act
        byte[] result = bytes.ToHex().FromHex();

        // Assert
        result.ShouldBe(bytes);
    }

    [Fact]
    public void ToHex_WhenBytesAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        byte[] bytes = null!;

        // Act
        Action act = () => bytes.ToHex();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("bytes");
    }

    [Theory]
    [InlineData(new byte[] { 0xFB, 0xFF, 0xBF }, "-_-_")]
    [InlineData(new byte[] { 0xFF }, "_w")]
    [InlineData(new byte[] { 0xFF, 0xFE }, "__4")]
    [InlineData(new byte[0], "")]
    public void ToBase64Url_WhenBytesAreGiven_ShouldUseTheUrlSafeAlphabetWithoutPadding(byte[] bytes, string expected)
    {
        // Act
        string result = bytes.ToBase64Url();

        // Assert
        result.ShouldBe(expected);
        result.ShouldNotContain("+");
        result.ShouldNotContain("/");
        result.ShouldNotContain("=");
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 0xFB })]
    [InlineData(new byte[] { 0xFB, 0xFF })]
    [InlineData(new byte[] { 0xFB, 0xFF, 0xBF })]
    [InlineData(new byte[] { 0xFB, 0xFF, 0xBF, 0x3E })]
    [InlineData(new byte[] { 0xFB, 0xFF, 0xBF, 0x3E, 0x3F })]
    public void ToBase64Url_WhenDecodedAgain_ShouldRoundTripForEveryPaddingLength(byte[] bytes)
    {
        // Act
        byte[] result = bytes.ToBase64Url().FromBase64Url();

        // Assert
        result.ShouldBe(bytes);
    }

    [Fact]
    public void ToBase64Url_WhenBytesAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        byte[] bytes = null!;

        // Act
        Action act = () => bytes.ToBase64Url();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("bytes");
    }
}
