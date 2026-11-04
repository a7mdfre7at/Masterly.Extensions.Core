using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringLayoutTests
{
    [Fact]
    public void Indent_WhenCountIsGiven_ShouldPrefixEveryLineWithSpaces()
    {
        // Act
        string result = "a\nb".Indent(2);

        // Assert
        result.Should().Be("  a\n  b");
    }

    [Fact]
    public void Indent_WhenTextHasBlankLines_ShouldLeaveThemEmpty()
    {
        // Act
        string result = "a\n\n  \nb".Indent("> ");

        // Assert
        result.Should().Be("> a\n\n  \n> b");
    }

    [Fact]
    public void Indent_WhenTextUsesWindowsLineEndings_ShouldKeepThem()
    {
        // Act
        string result = "a\r\nb\r\n".Indent(1);

        // Assert
        result.Should().Be(" a\r\n b\r\n");
    }

    [Fact]
    public void Indent_WhenTextIsEmpty_ShouldReturnEmpty()
    {
        // Act
        string result = string.Empty.Indent(4);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Indent_WhenCountIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "a".Indent(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("count");
    }

    [Fact]
    public void Indent_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.Indent(2);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Fact]
    public void Indent_WhenPrefixIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".Indent((string)null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("prefix");
    }

    [Fact]
    public void Dedent_WhenLinesShareAMargin_ShouldRemoveIt()
    {
        // Act
        string result = "    a\n      b\n    c".Dedent();

        // Assert
        result.Should().Be("a\n  b\nc");
    }

    [Fact]
    public void Dedent_WhenTextHasBlankLines_ShouldIgnoreThemAndMakeThemEmpty()
    {
        // Act
        string result = "  a\n\n      \n  b".Dedent();

        // Assert
        result.Should().Be("a\n\n\nb");
    }

    [Fact]
    public void Dedent_WhenMarginMixesTabsAndSpaces_ShouldRemoveOnlyTheCommonPrefix()
    {
        // Act
        string result = "\t  a\n\t b".Dedent();

        // Assert
        result.Should().Be(" a\nb");
    }

    [Fact]
    public void Dedent_WhenOneLineHasNoMargin_ShouldReturnTextUnchanged()
    {
        // Act
        string result = "  a\nb".Dedent();

        // Assert
        result.Should().Be("  a\nb");
    }

    [Fact]
    public void Dedent_WhenTextUsesWindowsLineEndings_ShouldKeepThem()
    {
        // Act
        string result = "  a\r\n  b".Dedent();

        // Assert
        result.Should().Be("a\r\nb");
    }

    [Fact]
    public void Dedent_WhenCountIsGiven_ShouldRemoveUpToThatManyCharacters()
    {
        // Act
        string result = "    a\n  b\n\tc\nd".Dedent(2);

        // Assert
        result.Should().Be("  a\nb\nc\nd");
    }

    [Fact]
    public void Dedent_WhenCountIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "a".Dedent(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("count");
    }

    [Fact]
    public void Dedent_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.Dedent();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Theory]
    [InlineData("hi", 6, "  hi  ")]
    [InlineData("hi", 7, "  hi   ")]
    [InlineData("hi", 2, "hi")]
    [InlineData("hello", 3, "hello")]
    [InlineData("", 3, "   ")]
    public void Center_WhenWidthIsGiven_ShouldPadBothSides(string text, int width, string expected)
    {
        // Act
        string result = text.Center(width);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Center_WhenPaddingIsGiven_ShouldUseIt()
    {
        // Act
        string result = "Title".Center(11, '=');

        // Assert
        result.Should().Be("===Title===");
    }

    [Fact]
    public void Center_WhenWidthIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "a".Center(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("width");
    }

    [Fact]
    public void Center_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.Center(5);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Theory]
    [InlineData("  a \t b\r\n c ", "a b c")]
    [InlineData("a", "a")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("a\n\n\nb", "a b")]
    public void NormalizeWhitespace_WhenCalled_ShouldCollapseRunsAndTrim(string text, string expected)
    {
        // Act
        string result = text.NormalizeWhitespace();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void NormalizeWhitespace_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.NormalizeWhitespace();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Theory]
    [InlineData("ab", 3, "ababab")]
    [InlineData("ab", 1, "ab")]
    [InlineData("ab", 0, "")]
    [InlineData("", 5, "")]
    public void Repeat_WhenCountIsGiven_ShouldRepeatTheText(string text, int count, string expected)
    {
        // Act
        string result = text.Repeat(count);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Repeat_WhenCountIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => "a".Repeat(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("count");
    }

    [Fact]
    public void Repeat_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.Repeat(2);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Theory]
    [InlineData('-', 3, "---")]
    [InlineData('x', 0, "")]
    public void Repeat_WhenReceiverIsAChar_ShouldBuildAString(char character, int count, string expected)
    {
        // Act
        string result = character.Repeat(count);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Repeat_WhenCharCountIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => '-'.Repeat(-1);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("count");
    }

    [Fact]
    public void TrimLines_WhenLinesHaveTrailingWhitespace_ShouldRemoveItAndKeepLineEndings()
    {
        // Act
        string result = "a  \r\nb \t\n  c \n".TrimLines();

        // Assert
        result.Should().Be("a\r\nb\n  c\n");
    }

    [Fact]
    public void TrimLines_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.TrimLines();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }
}
