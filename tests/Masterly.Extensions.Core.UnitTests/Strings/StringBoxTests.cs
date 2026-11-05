using System;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringBoxTests
{
    [Fact]
    public void ToBox_WhenGivenATitle_ShouldEmbedItInTheTopBorder()
    {
        // Act
        string box = "Hello\nWorld".ToBox("Greeting");

        // Assert
        box.ShouldBe(Lines(
            "┌─ Greeting ─┐",
            "│ Hello      │",
            "│ World      │",
            "└────────────┘"));
    }

    [Fact]
    public void ToBox_WhenGivenNoTitle_ShouldDrawAPlainFrame()
    {
        // Act
        string box = "Hello\nWorld".ToBox();

        // Assert
        box.ShouldBe(Lines(
            "┌───────┐",
            "│ Hello │",
            "│ World │",
            "└───────┘"));
    }

    [Fact]
    public void ToBox_WhenTitleIsShorterThanTheText_ShouldFillTheTopBorderWithDashes()
    {
        // Act
        string box = "Hello World".ToBox("Hi");

        // Assert
        box.ShouldBe(Lines(
            "┌─ Hi ────────┐",
            "│ Hello World │",
            "└─────────────┘"));
    }

    [Fact]
    public void ToBox_WhenTitleIsWiderThanTheText_ShouldWidenTheBox()
    {
        // Act
        string box = "Hi".ToBox("A longer title");

        // Assert
        box.ShouldBe(Lines(
            "┌─ A longer title ─┐",
            "│ Hi               │",
            "└──────────────────┘"));
    }

    [Fact]
    public void ToBox_WhenTitleIsEmpty_ShouldDrawAPlainFrame()
    {
        // Act
        string box = "x".ToBox(string.Empty);

        // Assert
        box.ShouldBe("x".ToBox());
    }

    [Fact]
    public void ToBox_WhenTextUsesWindowsLineEndings_ShouldNormalizeThem()
    {
        // Act
        string box = "a\r\nb\rc".ToBox();

        // Assert
        box.ShouldBe(Lines(
            "┌───┐",
            "│ a │",
            "│ b │",
            "│ c │",
            "└───┘"));
    }

    [Fact]
    public void ToBox_WhenTextIsEmpty_ShouldDrawAnEmptyRow()
    {
        // Act
        string box = string.Empty.ToBox();

        // Assert
        box.ShouldBe(Lines(
            "┌──┐",
            "│  │",
            "└──┘"));
    }

    [Fact]
    public void ToBox_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action plain = () => text.ToBox();
        Action titled = () => text.ToBox("title");

        // Assert
        Should.Throw<ArgumentNullException>(plain).ParamName.ShouldBe("text");
        Should.Throw<ArgumentNullException>(titled).ParamName.ShouldBe("text");
    }

    [Fact]
    public void ToBox_WhenTitleIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "x".ToBox(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("title");
    }

    private static string Lines(params string[] lines)
    {
        return string.Join(Environment.NewLine, lines);
    }
}
