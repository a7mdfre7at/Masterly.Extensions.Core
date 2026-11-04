using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringManipulationTests
{
    [Theory]
    [InlineData("abc", '/', "abc/")]
    [InlineData("abc/", '/', "abc/")]
    [InlineData("", '/', "/")]
    public void EnsureEndsWith_WhenCalled_ShouldAppendOnlyWhenMissing(string str, char c, string expected)
    {
        // Act
        string result = str.EnsureEndsWith(c);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void EnsureEndsWith_WhenComparisonIgnoresCase_ShouldTreatDifferentCaseAsPresent()
    {
        // Act
        string result = "abC".EnsureEndsWith('c', StringComparison.OrdinalIgnoreCase);

        // Assert
        result.Should().Be("abC");
    }

    [Fact]
    public void EnsureEndsWith_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.EnsureEndsWith('/');

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData("api", '/', "/api")]
    [InlineData("/api", '/', "/api")]
    [InlineData("", '/', "/")]
    public void EnsureStartsWith_WhenCalled_ShouldPrependOnlyWhenMissing(string str, char c, string expected)
    {
        // Act
        string result = str.EnsureStartsWith(c);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void EnsureStartsWith_WhenComparisonIgnoresCase_ShouldTreatDifferentCaseAsPresent()
    {
        // Act
        string result = "Abc".EnsureStartsWith('a', StringComparison.OrdinalIgnoreCase);

        // Assert
        result.Should().Be("Abc");
    }

    [Fact]
    public void EnsureStartsWith_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.EnsureStartsWith('/');

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData(3, "abc")]
    [InlineData(0, "")]
    [InlineData(6, "abcdef")]
    public void Left_WhenLengthInRange_ShouldReturnLeadingCharacters(int len, string expected)
    {
        // Act
        string result = "abcdef".Left(len);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public void Left_WhenLengthOutOfRange_ShouldThrowArgumentOutOfRangeException(int len)
    {
        // Act
        Action act = () => "abcdef".Left(len);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("len");
    }

    [Fact]
    public void Left_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.Left(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData(2, "ef")]
    [InlineData(0, "")]
    [InlineData(6, "abcdef")]
    public void Right_WhenLengthInRange_ShouldReturnTrailingCharacters(int len, string expected)
    {
        // Act
        string result = "abcdef".Right(len);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public void Right_WhenLengthOutOfRange_ShouldThrowArgumentOutOfRangeException(int len)
    {
        // Act
        Action act = () => "abcdef".Right(len);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("len");
    }

    [Fact]
    public void Right_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.Right(1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Fact]
    public void NormalizeLineEndings_WhenInputMixesLineEndings_ShouldUseEnvironmentNewLine()
    {
        // Arrange
        string newLine = Environment.NewLine;

        // Act
        string result = "a\nb\r\nc\rd".NormalizeLineEndings();

        // Assert
        result.Should().Be($"a{newLine}b{newLine}c{newLine}d");
    }

    [Fact]
    public void NormalizeLineEndings_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.NormalizeLineEndings();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    [InlineData(3, -1)]
    public void NthIndexOf_WhenCalled_ShouldReturnIndexOfNthOccurrence(int n, int expected)
    {
        // Act
        int result = "a-b-c".NthIndexOf('-', n);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NthIndexOf_WhenNIsNotPositive_ShouldThrowArgumentOutOfRangeException(int n)
    {
        // Act
        Action act = () => "a-b".NthIndexOf('-', n);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("n");
    }

    [Fact]
    public void NthIndexOf_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.NthIndexOf('-', 1);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData("File.txt", "File")]
    [InlineData("File.doc", "File.doc")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void RemovePostFix_WhenCalled_ShouldRemoveMatchingPostfix(string? str, string? expected)
    {
        // Act
        string? result = str.RemovePostFix(".txt", ".md");

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void RemovePostFix_WhenSeveralMatch_ShouldRemoveOnlyFirstMatchingPostfix()
    {
        // Act
        string result = "abc".RemovePostFix("c", "bc");

        // Assert
        result.Should().Be("ab");
    }

    [Fact]
    public void RemovePostFix_WhenPostfixesAreNullOrEmpty_ShouldReturnInputUnchanged()
    {
        // Act
        string nullArray = "abc".RemovePostFix((string[])null!);
        string emptyPostfix = "abc".RemovePostFix(string.Empty);

        // Assert
        nullArray.Should().Be("abc");
        emptyPostfix.Should().Be("abc");
    }

    [Fact]
    public void RemovePostFix_WhenComparisonIgnoresCase_ShouldMatchDifferentCase()
    {
        // Act
        string result = "FileTXT".RemovePostFix(StringComparison.OrdinalIgnoreCase, "txt");

        // Assert
        result.Should().Be("File");
    }

    [Theory]
    [InlineData("GetUser", "User")]
    [InlineData("FindUser", "FindUser")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void RemovePreFix_WhenCalled_ShouldRemoveMatchingPrefix(string? str, string? expected)
    {
        // Act
        string? result = str.RemovePreFix("Get", "Set");

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void RemovePreFix_WhenSeveralMatch_ShouldRemoveOnlyFirstMatchingPrefix()
    {
        // Act
        string result = "abc".RemovePreFix("a", "ab");

        // Assert
        result.Should().Be("bc");
    }

    [Fact]
    public void RemovePreFix_WhenAPrefixIsNullOrEmpty_ShouldSkipItAndTryTheNext()
    {
        // Act
        string result = "abc".RemovePreFix(StringComparison.Ordinal, string.Empty, null!, "ab");

        // Assert
        result.Should().Be("c");
    }

    [Fact]
    public void RemovePreFix_WhenComparisonIgnoresCase_ShouldMatchDifferentCase()
    {
        // Act
        string result = "getUser".RemovePreFix(StringComparison.OrdinalIgnoreCase, "GET");

        // Assert
        result.Should().Be("User");
    }

    [Fact]
    public void RemovePreFix_WhenPrefixesAreNull_ShouldReturnInputUnchanged()
    {
        // Act
        string result = "abc".RemovePreFix((string[])null!);

        // Assert
        result.Should().Be("abc");
    }

    [Theory]
    [InlineData("a-a-a", "a", "b", "b-a-a")]
    [InlineData("abc", "x", "y", "abc")]
    [InlineData("abc", "b", null, "ac")]
    [InlineData("abc", "abc", "", "")]
    public void ReplaceFirst_WhenCalled_ShouldReplaceOnlyFirstOccurrence(
        string str,
        string search,
        string? replace,
        string expected)
    {
        // Act
        string result = str.ReplaceFirst(search, replace);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ReplaceFirst_WhenComparisonIgnoresCase_ShouldMatchDifferentCase()
    {
        // Act
        string result = "Hello hello".ReplaceFirst("HELLO", "Bye", StringComparison.OrdinalIgnoreCase);

        // Assert
        result.Should().Be("Bye hello");
    }

    [Fact]
    public void ReplaceFirst_WhenSearchIsEmpty_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => "abc".ReplaceFirst(string.Empty, "x");

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("search");
    }

    [Fact]
    public void ReplaceFirst_WhenSearchIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abc".ReplaceFirst(null!, "x");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("search");
    }

    [Fact]
    public void ReplaceFirst_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.ReplaceFirst("a", "b");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Fact]
    public void Split_WhenSeparatorIsString_ShouldSplitOnWholeSeparator()
    {
        // Act (static call: string has its own instance Split(string) that would win otherwise)
        string[] result = StringExtensions.Split("a::b::c", "::");

        // Assert
        result.Should().Equal("a", "b", "c");
    }

    [Fact]
    public void Split_WhenOptionsRemoveEmptyEntries_ShouldDropEmptyParts()
    {
        // Act
        string[] result = StringExtensions.Split("a::::b", "::", StringSplitOptions.RemoveEmptyEntries);

        // Assert
        result.Should().Equal("a", "b");
    }

    [Fact]
    public void Split_WhenInputIsNullAndOptionsGiven_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => StringExtensions.Split(null!, "::", StringSplitOptions.None);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Fact]
    public void Split_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => StringExtensions.Split(null!, "::");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Fact]
    public void SplitToLines_WhenInputMixesLineEndings_ShouldSplitIntoFourLinesOnEveryOs()
    {
        // Act
        string[] result = "a\nb\r\nc\rd".SplitToLines();

        // Assert
        result.Should().Equal("a", "b", "c", "d");
    }

    [Fact]
    public void SplitToLines_WhenOptionsRemoveEmptyEntries_ShouldDropEmptyLines()
    {
        // Act
        string[] result = "a\n\nb\r\n".SplitToLines(StringSplitOptions.RemoveEmptyEntries);

        // Assert
        result.Should().Equal("a", "b");
    }

    [Fact]
    public void SplitToLines_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.SplitToLines();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData("abcdef", 3, "abc")]
    [InlineData("abc", 3, "abc")]
    [InlineData("ab", 3, "ab")]
    [InlineData("abc", 0, "")]
    [InlineData(null, 3, null)]
    public void Truncate_WhenCalled_ShouldKeepStart(string? str, int maxLength, string? expected)
    {
        // Act
        string? result = str.Truncate(maxLength);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Truncate_WhenMaxLengthIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "abc".Truncate(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxLength");
    }

    [Theory]
    [InlineData("abcdef", 3, "def")]
    [InlineData("ab", 3, "ab")]
    [InlineData(null, 3, null)]
    public void TruncateFromBeginning_WhenCalled_ShouldKeepEnd(string? str, int maxLength, string? expected)
    {
        // Act
        string? result = str.TruncateFromBeginning(maxLength);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void TruncateFromBeginning_WhenMaxLengthIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "abc".TruncateFromBeginning(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxLength");
    }

    [Theory]
    [InlineData("abcdefghij", 6, "abc...")]
    [InlineData("abcdef", 6, "abcdef")]
    [InlineData("abcdef", 3, "...")]
    [InlineData("abcdef", 2, "..")]
    [InlineData("abcdef", 0, "")]
    [InlineData(null, 6, null)]
    public void TruncateWithPostfix_WhenUsingDefaultPostfix_ShouldNeverExceedMaxLength(
        string? str,
        int maxLength,
        string? expected)
    {
        // Act
        string? result = str.TruncateWithPostfix(maxLength);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void TruncateWithPostfix_WhenCustomPostfixGiven_ShouldUseIt()
    {
        // Act
        string result = "abcdefghij".TruncateWithPostfix(6, "!");

        // Assert
        result.Should().Be("abcde!");
    }

    [Fact]
    public void TruncateWithPostfix_WhenPostfixIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "abcdef".TruncateWithPostfix(3, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("postfix");
    }

    [Fact]
    public void TruncateWithPostfix_WhenMaxLengthIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "abc".TruncateWithPostfix(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxLength");
    }

    [Theory]
    [InlineData("key=[value]", "[", "]", "value")]
    [InlineData("a[]b", "[", "]", "")]
    [InlineData("<b>bold</b> <b>x</b>", "<b>", "</b>", "bold")]
    [InlineData("no delimiters", "[", "]", null)]
    [InlineData("only [start", "[", "]", null)]
    [InlineData("end] before [start", "[", "]", null)]
    public void Between_WhenCalled_ShouldReturnTextBetweenDelimiters(
        string str,
        string start,
        string end,
        string? expected)
    {
        // Act
        string? result = str.Between(start, end);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Between_WhenComparisonIgnoresCase_ShouldMatchDifferentCase()
    {
        // Act
        string? result = "<B>x</b>".Between("<b>", "</B>", StringComparison.OrdinalIgnoreCase);

        // Assert
        result.Should().Be("x");
    }

    [Fact]
    public void Between_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.Between("[", "]");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Fact]
    public void Between_WhenStartIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".Between(null!, "]");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("start");
    }

    [Fact]
    public void Between_WhenEndIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".Between("[", null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("end");
    }

    [Fact]
    public void Mask_WhenUsingDefaults_ShouldKeepLastFourCharacters()
    {
        // Act
        string result = "4111111111111111".Mask();

        // Assert
        result.Should().Be("************1111");
    }

    [Theory]
    [InlineData("1234567890", 4, 4, '*', "1234**7890")]
    [InlineData("1234567890", 2, 0, '#', "12########")]
    [InlineData("1234567890", 0, 0, '*', "**********")]
    [InlineData("abc", 0, 4, '*', "***")]
    [InlineData("abcd", 2, 2, '*', "****")]
    [InlineData("", 0, 4, '*', "")]
    public void Mask_WhenCalled_ShouldHideMiddleAndKeepLength(
        string str,
        int keepStart,
        int keepEnd,
        char maskChar,
        string expected)
    {
        // Act
        string result = str.Mask(keepStart, keepEnd, maskChar);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Mask_WhenKeepStartIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "abcdef".Mask(keepStart: -1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("keepStart");
    }

    [Fact]
    public void Mask_WhenKeepEndIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "abcdef".Mask(keepEnd: -1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("keepEnd");
    }

    [Fact]
    public void Mask_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string str = null!;

        // Act
        Action act = () => str.Mask();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("str");
    }

    [Theory]
    [InlineData("ahmad@example.com", "a****@example.com")]
    [InlineData("ab@example.com", "a*@example.com")]
    [InlineData("a@example.com", "*@example.com")]
    [InlineData("@example.com", "@example.com")]
    [InlineData("first@second@example.com", "f***********@example.com")]
    [InlineData("not-an-email", "************")]
    public void MaskEmail_WhenCalled_ShouldHideLocalPartExceptFirstCharacter(string email, string expected)
    {
        // Act
        string result = email.MaskEmail();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MaskEmail_WhenMaskCharGiven_ShouldUseIt()
    {
        // Act
        string result = "ahmad@example.com".MaskEmail('#');

        // Assert
        result.Should().Be("a####@example.com");
    }

    [Fact]
    public void MaskEmail_WhenInputIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string email = null!;

        // Act
        Action act = () => email.MaskEmail();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("email");
    }
}
