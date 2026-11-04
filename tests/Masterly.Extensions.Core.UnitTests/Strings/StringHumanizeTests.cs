using System;
using System.Collections.Generic;
using System.Globalization;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringHumanizeTests
{
    [Fact]
    public void FormatWith_WhenTemplateNamesProperties_ShouldFillThem()
    {
        // Act
        string result = "Hi {Name}, you are {Age}.".FormatWith(new { Name = "Ann", Age = 30 });

        // Assert
        result.Should().Be("Hi Ann, you are 30.");
    }

    [Fact]
    public void FormatWith_WhenPlaceholderIsANestedPath_ShouldReadTheNestedProperty()
    {
        // Arrange
        object source = new { Address = new { City = "Amman" } };

        // Act
        string result = "City: {Address.City}".FormatWith(source);

        // Assert
        result.Should().Be("City: Amman");
    }

    [Fact]
    public void FormatWith_WhenPlaceholderHasFormat_ShouldApplyItWithTheCurrentCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string result = "Total: {Total:N2}".FormatWith(new { Total = 1234.5m });

        // Assert
        result.Should().Be("Total: 1.234,50");
    }

    [Fact]
    public void FormatWith_WhenProviderIsGiven_ShouldUseItInsteadOfTheCurrentCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string result = "Total: {Total:N2}".FormatWith(new { Total = 1234.5m }, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("Total: 1,234.50");
    }

    [Fact]
    public void FormatWith_WhenFormatContainsAColon_ShouldKeepTheWholeFormat()
    {
        // Arrange
        DateTime when = new DateTime(2024, 5, 17, 13, 45, 0);

        // Act
        string result = "{When:yyyy-MM-dd HH:mm}".FormatWith(new { When = when }, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("2024-05-17 13:45");
    }

    [Fact]
    public void FormatWith_WhenTemplateHasDoubledBraces_ShouldWriteLiteralBraces()
    {
        // Act
        string result = "{{Name}} is {Name}, }} too".FormatWith(new { Name = "Ann" });

        // Assert
        result.Should().Be("{Name} is Ann, } too");
    }

    [Fact]
    public void FormatWith_WhenSourceIsADictionary_ShouldReadItsKeys()
    {
        // Arrange
        Dictionary<string, object?> values = new Dictionary<string, object?> { ["Name"] = "Ann", ["Count"] = 3 };

        // Act
        string result = "{Name} has {Count} items".FormatWith(values);

        // Assert
        result.Should().Be("Ann has 3 items");
    }

    [Fact]
    public void FormatWith_WhenValueIsNull_ShouldWriteEmptyString()
    {
        // Arrange
        Dictionary<string, object?> values = new Dictionary<string, object?> { ["Name"] = null };

        // Act
        string result = "[{Name}] [{Name:N2}]".FormatWith(values);

        // Assert
        result.Should().Be("[] []");
    }

    [Fact]
    public void FormatWith_WhenNestedPathPassesThroughNull_ShouldWriteEmptyString()
    {
        // Act
        string result = "[{Address.City}]".FormatWith(new { Address = (object?)null });

        // Assert
        result.Should().Be("[]");
    }

    [Fact]
    public void FormatWith_WhenTemplateHasNoPlaceholders_ShouldReturnItUnchanged()
    {
        // Act
        string result = "plain text".FormatWith(new { Name = "Ann" });

        // Assert
        result.Should().Be("plain text");
    }

    [Theory]
    [InlineData("Hi {Missing}")]
    [InlineData("Hi {Address.Missing}")]
    [InlineData("Hi {Name")]
    [InlineData("Hi } there")]
    [InlineData("Hi {}")]
    public void FormatWith_WhenTemplateIsInvalidForTheSource_ShouldThrowFormatException(string template)
    {
        // Arrange
        object source = new { Name = "Ann", Address = new { City = "Amman" } };

        // Act
        Action act = () => template.FormatWith(source);

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void FormatWith_WhenDictionaryHasNoSuchKey_ShouldThrowFormatException()
    {
        // Arrange
        Dictionary<string, object?> values = new Dictionary<string, object?> { ["Name"] = "Ann" };

        // Act
        Action act = () => "{Age}".FormatWith(values);

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void FormatWith_WhenTemplateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string template = null!;

        // Act
        Action act = () => template.FormatWith(new { Name = "Ann" });

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("template");
    }

    [Fact]
    public void FormatWith_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object source = null!;

        // Act
        Action act = () => "{Name}".FormatWith(source);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData("item", "items")]
    [InlineData("box", "boxes")]
    [InlineData("church", "churches")]
    [InlineData("dish", "dishes")]
    [InlineData("bus", "buses")]
    [InlineData("city", "cities")]
    [InlineData("day", "days")]
    [InlineData("person", "people")]
    [InlineData("child", "children")]
    [InlineData("knife", "knives")]
    [InlineData("sheep", "sheep")]
    [InlineData("credit card", "credit cards")]
    [InlineData("Box", "Boxes")]
    [InlineData("BOX", "BOXES")]
    [InlineData("CITY", "CITIES")]
    [InlineData("CAT", "CATS")]
    [InlineData("CD-ROM", "CD-ROMS")]
    [InlineData("Person", "People")]
    [InlineData("PERSON", "PEOPLE")]
    [InlineData("", "")]
    public void Pluralize_WhenCalled_ShouldReturnTheEnglishPlural(string word, string expected)
    {
        // Act
        string result = word.Pluralize();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Pluralize_WhenWordIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string word = null!;

        // Act
        Action act = () => word.Pluralize();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("word");
    }

    [Theory]
    [InlineData("item", 1, "1 item")]
    [InlineData("item", -1, "-1 item")]
    [InlineData("item", 0, "0 items")]
    [InlineData("item", 3, "3 items")]
    [InlineData("item", -2, "-2 items")]
    [InlineData("person", 0, "0 people")]
    [InlineData("person", 1, "1 person")]
    public void ToQuantity_WhenCalled_ShouldCombineCountWithTheRightForm(string word, int count, string expected)
    {
        // Act
        string result = word.ToQuantity(count);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToQuantity_WhenCurrentCultureGroupsDigits_ShouldStillWriteTheCountInvariantly()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        string result = "file".ToQuantity(12345);

        // Assert
        result.Should().Be("12345 files");
    }

    [Fact]
    public void ToQuantity_WhenWordIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string word = null!;

        // Act
        Action act = () => word.ToQuantity(2);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("word");
    }

    [Theory]
    [InlineData("4111111111111111")]
    [InlineData("4111 1111 1111 1111")]
    [InlineData("4111-1111-1111-1111")]
    [InlineData("5555555555554444")]
    [InlineData("378282246310005")]
    [InlineData("000000000000")]
    [InlineData("0000000000000000000")]
    public void IsValidCreditCard_WhenNumberPassesLengthAndLuhnChecks_ShouldReturnTrue(string number)
    {
        // Act
        bool result = number.IsValidCreditCard();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("4111111111111112")]
    [InlineData("4111a11111111111")]
    [InlineData("4111.1111.1111.1111")]
    [InlineData("00000000000")]
    [InlineData("00000000000000000000")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void IsValidCreditCard_WhenNumberFailsACheck_ShouldReturnFalse(string? number)
    {
        // Act
        bool result = number.IsValidCreditCard();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("MMXXIV", 2024)]
    [InlineData("mmxxiv", 2024)]
    [InlineData("McMxCiV", 1994)]
    [InlineData("  XIV  ", 14)]
    [InlineData("I", 1)]
    [InlineData("MMMCMXCIX", 3999)]
    public void FromRoman_WhenNumeralIsStandard_ShouldReturnTheNumber(string roman, int expected)
    {
        // Act
        int result = roman.FromRoman();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("IIII")]
    [InlineData("VX")]
    [InlineData("IIV")]
    [InlineData("MMMM")]
    [InlineData("ABC")]
    [InlineData("X I")]
    [InlineData("")]
    [InlineData("   ")]
    public void FromRoman_WhenNumeralIsNotStandard_ShouldThrowFormatException(string roman)
    {
        // Act
        Action act = () => roman.FromRoman();

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void FromRoman_WhenNumeralIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string roman = null!;

        // Act
        Action act = () => roman.FromRoman();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("roman");
    }

    [Fact]
    public void FromShortId_WhenIdIsAllAs_ShouldReturnEmptyGuid()
    {
        // Act
        Guid result = "AAAAAAAAAAAAAAAAAAAAAA".FromShortId();

        // Assert
        result.Should().Be(Guid.Empty);
    }

    [Theory]
    [InlineData("AAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("")]
    [InlineData("AAAAAAAAAAAAAAAAAAAA+A")]
    [InlineData("AAAAAAAAAAAAAAAAAAAA/A")]
    [InlineData("AAAAAAAAAAAAAAAAAAAA=A")]
    [InlineData("AAAAAAAAAAAAAAAAAAAA A")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAB")]
    public void FromShortId_WhenIdIsInvalid_ShouldThrowFormatException(string shortId)
    {
        // Act
        Action act = () => shortId.FromShortId();

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void FromShortId_WhenIdIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string shortId = null!;

        // Act
        Action act = () => shortId.FromShortId();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("shortId");
    }
}
