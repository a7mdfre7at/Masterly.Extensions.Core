using System;
using System.IO;
using System.Linq;
using System.Text;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringTextTests
{
    [Fact]
    public void Wrap_WhenSentenceIsLongerThanTheWidth_ShouldBreakBetweenWords()
    {
        // Act
        string result = "The quick brown fox jumps over the lazy dog".Wrap(20);

        // Assert
        result.ShouldBe(Lines("The quick brown fox", "jumps over the lazy", "dog"));
    }

    [Fact]
    public void Wrap_WhenTextHasLineBreaks_ShouldKeepThem()
    {
        // Act
        string result = "one two\r\nthree four five\n\nsix".Wrap(10);

        // Assert
        result.ShouldBe(Lines("one two", "three four", "five", string.Empty, "six"));
    }

    [Fact]
    public void Wrap_WhenAWordIsLongerThanTheWidth_ShouldSplitIt()
    {
        // Act
        string result = "hi abcdefghij".Wrap(4);

        // Assert
        result.ShouldBe(Lines("hi", "abcd", "efgh", "ij"));
    }

    [Fact]
    public void Wrap_WhenTextFitsTheWidth_ShouldReturnItUnchanged()
    {
        // Act
        string result = "short text".Wrap(80);

        // Assert
        result.ShouldBe("short text");
    }

    [Fact]
    public void Wrap_WhenTextIsLong_ShouldKeepEveryLineWithinTheWidth()
    {
        // Arrange
        string text = string.Join(" ", Enumerable.Repeat("lorem ipsum dolor sit amet consectetur", 20));

        // Act
        string[] lines = text.Wrap(12).Split(Environment.NewLine);

        // Assert
        lines.Count().ShouldBeGreaterThan(1);
        lines.ShouldAllBe(line => line.Length <= 12 && line.Length > 0);
    }

    [Fact]
    public void Wrap_WhenTextIsEmpty_ShouldReturnEmpty()
    {
        // Act
        string result = string.Empty.Wrap(10);

        // Assert
        result.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Wrap_WhenWidthIsBelowOne_ShouldThrowArgumentOutOfRangeException(int width)
    {
        // Act
        Action act = () => "text".Wrap(width);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("width");
    }

    [Fact]
    public void Wrap_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.Wrap(10);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Theory]
    [InlineData("abc", "cba")]
    [InlineData("👍🏽 héllo", "olléh 👍🏽")]
    [InlineData("éx", "xé")]
    [InlineData("🇯🇴🇪🇬", "🇪🇬🇯🇴")]
    [InlineData("a", "a")]
    [InlineData("", "")]
    public void ReverseText_WhenCalled_ShouldReverseUserVisibleCharacters(string text, string expected)
    {
        // Act
        string result = text.ReverseText();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void ReverseText_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ReverseText();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Theory]
    [InlineData("Hello, world!", 2)]
    [InlineData("  one   two\nthree\t four  ", 4)]
    [InlineData("Hello - world ... !", 2)]
    [InlineData("it's 2026", 2)]
    [InlineData("", 0)]
    [InlineData("   \r\n ", 0)]
    [InlineData("-- ** !!", 0)]
    public void WordCount_WhenCalled_ShouldCountTokensThatContainALetterOrDigit(string text, int expected)
    {
        // Act
        int result = text.WordCount();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void WordCount_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.WordCount();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Fact]
    public void ReadingTime_WhenTextHas400Words_ShouldTakeTwoMinutesAtTheDefaultSpeed()
    {
        // Arrange
        string text = Words(400);

        // Act
        TimeSpan result = text.ReadingTime();

        // Assert
        result.ShouldBe(TimeSpan.FromMinutes(2));
    }

    [Fact]
    public void ReadingTime_WhenSpeedIsGiven_ShouldUseIt()
    {
        // Arrange
        string text = Words(50);

        // Act
        TimeSpan result = text.ReadingTime(100);

        // Assert
        result.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void ReadingTime_WhenTextIsEmpty_ShouldReturnZero()
    {
        // Act
        TimeSpan result = string.Empty.ReadingTime();

        // Assert
        result.ShouldBe(TimeSpan.Zero);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void ReadingTime_WhenSpeedIsBelowOne_ShouldThrowArgumentOutOfRangeException(int wordsPerMinute)
    {
        // Act
        Action act = () => "text".ReadingTime(wordsPerMinute);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("wordsPerMinute");
    }

    [Fact]
    public void ReadingTime_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ReadingTime();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Fact]
    public void ReadingTimeWithSpeed_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ReadingTime(100);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Theory]
    [InlineData("Hello, world")]
    [InlineData("مرحبا 👍🏽 héllo — ünïcödé")]
    [InlineData("")]
    [InlineData("line one\r\nline two\n")]
    public void Decompress_WhenGivenTheOutputOfCompress_ShouldRestoreTheText(string text)
    {
        // Arrange
        string compressed = text.Compress();

        // Act
        string result = compressed.Decompress();

        // Assert
        result.ShouldBe(text);
    }

    [Fact]
    public void Compress_WhenCalled_ShouldReturnBase64OfGZipData()
    {
        // Act
        string compressed = "some text".Compress();

        // Assert
        byte[] bytes = Convert.FromBase64String(compressed);
        bytes.Take(2).ShouldBe(new[] { (byte)0x1F, (byte)0x8B });
    }

    [Fact]
    public void Compress_WhenTextIsRepetitive_ShouldBeShorterThanTheText()
    {
        // Arrange
        string json = string.Concat(Enumerable.Repeat("{\"name\":\"value\",\"count\":42},", 200));

        // Act
        string compressed = json.Compress();

        // Assert
        compressed.Length.ShouldBeLessThan(json.Length / 10);
    }

    [Fact]
    public void Compress_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.Compress();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("text");
    }

    [Fact]
    public void Decompress_WhenTextIsNotBase64_ShouldThrowFormatException()
    {
        // Act
        Action act = () => "not base64!".Decompress();

        // Assert
        Should.Throw<FormatException>(act);
    }

    [Fact]
    public void Decompress_WhenDataIsNotGZip_ShouldThrowInvalidDataException()
    {
        // Arrange
        string plainBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes("plain text, not gzip"));

        // Act
        Action act = () => plainBase64.Decompress();

        // Assert
        Should.Throw<InvalidDataException>(act);
    }

    [Fact]
    public void Decompress_WhenOutputExceedsTheLimit_ShouldThrowInvalidDataException()
    {
        // Arrange
        string compressed = new string('a', 2000).Compress();

        // Act
        Action act = () => compressed.Decompress(maxDecompressedBytes: 100);

        // Assert
        Should.Throw<InvalidDataException>(act);
    }

    [Fact]
    public void Decompress_WhenOutputIsExactlyTheLimit_ShouldRestoreTheText()
    {
        // Arrange
        string text = new string('a', 100);
        string compressed = text.Compress();

        // Act
        string result = compressed.Decompress(maxDecompressedBytes: 100);

        // Assert
        result.ShouldBe(text);
    }

    [Fact]
    public void Decompress_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string compressed = null!;

        // Act
        Action act = () => compressed.Decompress();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("compressed");
    }

    private static string Lines(params string[] lines)
    {
        return string.Join(Environment.NewLine, lines);
    }

    private static string Words(int count)
    {
        return string.Join(" ", Enumerable.Repeat("word", count));
    }
}
