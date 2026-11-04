using System;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringCompareTests
{
    [Fact]
    public void DiffLines_WhenTextsAreIdentical_ShouldMarkEveryLineUnchanged()
    {
        // Arrange
        string text = "name: api\n\nport: 80";

        // Act
        string result = text.DiffLines(text);

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "  name: api", string.Empty, "  port: 80"));
    }

    [Fact]
    public void DiffLines_WhenOneLineChanged_ShouldShowTheRemovedLineThenTheAddedLine()
    {
        // Arrange
        string oldText = "name: api\nport: 80\nhost: local";
        string newText = "name: api\nport: 8080\nhost: local";

        // Act
        string result = oldText.DiffLines(newText);

        // Assert
        result.Should().Be(string.Join(
            Environment.NewLine,
            "  name: api",
            "- port: 80",
            "+ port: 8080",
            "  host: local"));
    }

    [Fact]
    public void DiffLines_WhenALineIsAddedAtTheEnd_ShouldMarkItAdded()
    {
        // Act
        string result = "a\nb".DiffLines("a\nb\nc");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "  a", "  b", "+ c"));
    }

    [Fact]
    public void DiffLines_WhenALineIsRemovedAtTheStart_ShouldMarkItRemoved()
    {
        // Act
        string result = "x\na\nb".DiffLines("a\nb");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "- x", "  a", "  b"));
    }

    [Fact]
    public void DiffLines_WhenLinesAreInsertedInTheMiddle_ShouldKeepTheCommonLinesUnchanged()
    {
        // Act
        string result = "a\nb\nc\nd".DiffLines("a\nx\nb\nd");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "  a", "+ x", "  b", "- c", "  d"));
    }

    [Fact]
    public void DiffLines_WhenOldTextIsEmpty_ShouldShowEveryNewLineAdded()
    {
        // Act
        string result = string.Empty.DiffLines("a\nb");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "+ a", "+ b"));
    }

    [Fact]
    public void DiffLines_WhenNewTextIsEmpty_ShouldShowEveryOldLineRemoved()
    {
        // Act
        string result = "a\nb".DiffLines(string.Empty);

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "- a", "- b"));
    }

    [Fact]
    public void DiffLines_WhenBothTextsAreEmpty_ShouldReturnAnEmptyString()
    {
        // Act
        string result = string.Empty.DiffLines(string.Empty);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void DiffLines_WhenOnlyLineEndingsDiffer_ShouldReportNoChanges()
    {
        // Act
        string result = "a\r\nb\rc".DiffLines("a\nb\nc");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "  a", "  b", "  c"));
    }

    [Fact]
    public void DiffLines_WhenOnlyTrailingSpacesWereAdded_ShouldShowTheSpacesOnTheAddedLine()
    {
        // Act
        string result = "foo".DiffLines("foo  ");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "- foo", "+ foo  "));
    }

    [Fact]
    public void DiffLines_WhenOnlyATrailingTabWasRemoved_ShouldShowTheTabOnTheRemovedLine()
    {
        // Act
        string result = "x\t".DiffLines("x");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "- x\t", "+ x"));
    }

    [Fact]
    public void DiffLines_WhenAnUnchangedLineIsOnlyWhiteSpace_ShouldKeepItsWhiteSpace()
    {
        // Act
        string result = "a\n  \nb".DiffLines("a\n  \nb");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "  a", "    ", "  b"));
    }

    [Fact]
    public void DiffLines_WhenAnEmptyLineIsRemoved_ShouldWriteOnlyTheMarker()
    {
        // Act
        string result = "a\n\nb".DiffLines("a\nb");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "  a", "-", "  b"));
    }

    [Fact]
    public void DiffLines_WhenAnEmptyLineIsAdded_ShouldWriteOnlyTheMarker()
    {
        // Act
        string result = "a\nb".DiffLines("a\n\nb");

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "  a", "+", "  b"));
    }

    [Fact]
    public void DiffLines_WhenOldTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string oldText = null!;

        // Act
        Action act = () => oldText.DiffLines("a");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("oldText");
    }

    [Fact]
    public void DiffLines_WhenNewTextIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => "a".DiffLines(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("newText");
    }

    [Fact]
    public void PrettyJson_WhenJsonIsCompact_ShouldIndentWithTwoSpacesAndKeepArabicUnescaped()
    {
        // Arrange
        string json = "{\"name\":\"أحمد\",\"tags\":[1,2],\"address\":{\"city\":\"Amman\"}}";

        // Act
        string result = json.PrettyJson();

        // Assert
        result.Should().Be(string.Join(
            Environment.NewLine,
            "{",
            "  \"name\": \"أحمد\",",
            "  \"tags\": [",
            "    1,",
            "    2",
            "  ],",
            "  \"address\": {",
            "    \"city\": \"Amman\"",
            "  }",
            "}"));
    }

    [Fact]
    public void PrettyJson_WhenJsonContainsAnHtmlTag_ShouldKeepTheAngleBracketsEscaped()
    {
        // Arrange
        string json = "{\"html\":\"\\u003cimg src=x onerror=alert(1)\\u003e\"}";

        // Act
        string result = json.PrettyJson();

        // Assert
        result.Should().Be(string.Join(
            Environment.NewLine,
            "{",
            "  \"html\": \"\\u003Cimg src=x onerror=alert(1)\\u003E\"",
            "}"));
    }

    [Fact]
    public void PrettyJson_WhenJsonContainsAnEmoji_ShouldWriteItAsAnEscapedSurrogatePair()
    {
        // Arrange
        string json = "{\"e\":\"\uD83D\uDE00\"}";

        // Act
        string result = json.PrettyJson();

        // Assert
        result.Should().Be(string.Join(Environment.NewLine, "{", "  \"e\": \"\\uD83D\\uDE00\"", "}"));
    }

    [Fact]
    public void PrettyJson_WhenJsonHasAnEscapedUnpairedSurrogate_ShouldThrowJsonException()
    {
        // Act
        Action act = () => "\"\\ud800\"".PrettyJson();

        // Assert
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void PrettyJson_WhenJsonIsAScalar_ShouldReturnIt()
    {
        // Act
        string result = " 42 ".PrettyJson();

        // Assert
        result.Should().Be("42");
    }

    [Fact]
    public void PrettyJson_WhenJsonIsInvalid_ShouldThrowJsonException()
    {
        // Act
        Action act = () => "{\"a\":".PrettyJson();

        // Assert
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void PrettyJson_WhenJsonIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string json = null!;

        // Act
        Action act = () => json.PrettyJson();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("json");
    }

    [Fact]
    public void MinifyJson_WhenJsonHasWhiteSpace_ShouldRemoveOnlyInsignificantWhiteSpace()
    {
        // Arrange
        string json = string.Join(
            Environment.NewLine,
            "{",
            "  \"a\" : [ 1, 2 ],",
            "  \"b\": \"x y\",",
            "  \"c\": \"عربي\"",
            "}");

        // Act
        string result = json.MinifyJson();

        // Assert
        result.Should().Be("{\"a\":[1,2],\"b\":\"x y\",\"c\":\"عربي\"}");
    }

    [Fact]
    public void MinifyJson_WhenJsonContainsAnEscapedScriptTag_ShouldKeepItEscaped()
    {
        // Arrange
        string json = "{\"a\": \"\\u003c/script\\u003e\\u003cscript\\u003ealert(1)\\u003c/script\\u003e\"}";

        // Act
        string result = json.MinifyJson();

        // Assert
        result.Should().Be(
            "{\"a\":\"\\u003C/script\\u003E\\u003Cscript\\u003Ealert(1)\\u003C/script\\u003E\"}");
    }

    [Fact]
    public void MinifyJson_WhenJsonContainsRawHtmlSensitiveCharacters_ShouldEscapeThem()
    {
        // Arrange
        string json = "{\"a\": \"<b>&'\"}";

        // Act
        string result = json.MinifyJson();

        // Assert
        result.Should().Be("{\"a\":\"\\u003Cb\\u003E\\u0026\\u0027\"}");
    }

    [Fact]
    public void MinifyJson_WhenJsonHasAnEscapedUnpairedSurrogate_ShouldThrowJsonException()
    {
        // Act
        Action act = () => "{\"a\":\"\\udc00\"}".MinifyJson();

        // Assert
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void MinifyJson_WhenTextHasARawUnpairedSurrogate_ShouldThrowJsonException()
    {
        // Arrange
        string json = "{\"a\":\"hi \uD83D\"}";

        // Act
        Action act = () => json.MinifyJson();

        // Assert
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void MinifyJson_WhenJsonIsInvalid_ShouldThrowJsonException()
    {
        // Act
        Action act = () => "{'a': 1}".MinifyJson();

        // Assert
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void MinifyJson_WhenJsonIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string json = null!;

        // Act
        Action act = () => json.MinifyJson();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("json");
    }

    [Theory]
    [InlineData("one two", 5, "one two")]
    [InlineData("one two", 2, "one two")]
    [InlineData("one two ", 2, "one two ")]
    [InlineData("one two three four", 2, "one two...")]
    [InlineData("one  two\n\nthree", 2, "one  two...")]
    [InlineData("one,\ttwo three", 1, "one,...")]
    [InlineData("  one two", 1, "  one...")]
    [InlineData("", 1, "")]
    [InlineData("The food was great and the service too", 5, "The food was great and...")]
    public void TruncateWords_WhenCalled_ShouldKeepWholeWordsAndAddEllipsisWhenCut(
        string text,
        int maxWords,
        string expected)
    {
        // Act
        string result = text.TruncateWords(maxWords);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TruncateWords_WhenMaxWordsIsBelowOne_ShouldThrowArgumentOutOfRangeException(int maxWords)
    {
        // Act
        Action act = () => "one two".TruncateWords(maxWords);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxWords");
    }

    [Fact]
    public void TruncateWords_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.TruncateWords(3);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }

    [Fact]
    public void Highlight_WhenTermAppearsInSeveralCases_ShouldWrapEveryMatchKeepingItsCase()
    {
        // Act
        string result = "Hello hello HELLO".Highlight("hello", "<mark>", "</mark>");

        // Assert
        result.Should().Be("<mark>Hello</mark> <mark>hello</mark> <mark>HELLO</mark>");
    }

    [Fact]
    public void Highlight_WhenTextContainsMarkup_ShouldEncodeItByDefault()
    {
        // Act
        string result = "<b>bold</b> text".Highlight("text", "<mark>", "</mark>");

        // Assert
        result.Should().Be("&lt;b&gt;bold&lt;/b&gt; <mark>text</mark>");
    }

    [Fact]
    public void Highlight_WhenTermContainsMarkup_ShouldMatchItInEncodedForm()
    {
        // Act
        string result = "use <b> tags".Highlight("<b>", "<mark>", "</mark>");

        // Assert
        result.Should().Be("use <mark>&lt;b&gt;</mark> tags");
    }

    [Fact]
    public void Highlight_WhenTermIsAnAmpersand_ShouldMatchTheEncodedEntity()
    {
        // Act
        string result = "Tom & Jerry".Highlight("&", "<b>", "</b>");

        // Assert
        result.Should().Be("Tom <b>&amp;</b> Jerry");
    }

    [Fact]
    public void Highlight_WhenTermMatchesInsideAnEncodedEntity_ShouldNotBreakTheEntity()
    {
        // Act
        string result = "Fish & chips, damp".Highlight("amp", "<b>", "</b>");

        // Assert
        result.Should().Be("Fish &amp; chips, d<b>amp</b>");
    }

    [Fact]
    public void Highlight_WhenHtmlEncodeIsFalse_ShouldLeaveTheTextRaw()
    {
        // Act
        string result = "<i>x</i> and x".Highlight("x", "[", "]", htmlEncode: false);

        // Assert
        result.Should().Be("<i>[x]</i> and [x]");
    }

    [Fact]
    public void Highlight_WhenTermIsNotFound_ShouldReturnTheEncodedText()
    {
        // Act
        string result = "a < b".Highlight("zzz", "[", "]");

        // Assert
        result.Should().Be("a &lt; b");
    }

    [Fact]
    public void Highlight_WhenTermIsEmpty_ShouldReturnTheEncodedText()
    {
        // Act
        string result = "a < b".Highlight(string.Empty, "[", "]");

        // Assert
        result.Should().Be("a &lt; b");
    }

    [Fact]
    public void Highlight_WhenTermIsEmptyAndHtmlEncodeIsFalse_ShouldReturnTheTextUnchanged()
    {
        // Act
        string result = "a < b".Highlight(string.Empty, "[", "]", htmlEncode: false);

        // Assert
        result.Should().Be("a < b");
    }

    [Theory]
    [InlineData(null, "t", "[", "]", "text")]
    [InlineData("text", null, "[", "]", "term")]
    [InlineData("text", "t", null, "]", "before")]
    [InlineData("text", "t", "[", null, "after")]
    public void Highlight_WhenAnArgumentIsNull_ShouldThrowArgumentNullException(
        string? text,
        string? term,
        string? before,
        string? after,
        string parameterName)
    {
        // Act
        Action act = () => text!.Highlight(term!, before!, after!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName(parameterName);
    }

    [Fact]
    public void DiffLines_WhenTheChangedBlockIsTooLargeToAlign_ShouldListTheOldLinesAsRemovedThenTheNewLinesAsAdded()
    {
        // Arrange: 4,001 x 4,001 differing lines exceed the alignment table limit of 16 million cells.
        const int changedLines = 4_001;
        string oldText = string.Join(
            "\n",
            Enumerable.Range(0, changedLines).Select(i => $"old {i}").Prepend("same").Append("end"));
        string newText = string.Join(
            "\n",
            Enumerable.Range(0, changedLines).Select(i => $"new {i}").Prepend("same").Append("end"));

        // Act
        string[] lines = oldText.DiffLines(newText).Split(Environment.NewLine);

        // Assert
        lines.Should().HaveCount((2 * changedLines) + 2);
        lines[0].Should().Be("  same");
        lines.Skip(1).Take(changedLines)
            .Should().OnlyContain(line => line.StartsWith("- old ", StringComparison.Ordinal));
        lines.Skip(1 + changedLines).Take(changedLines)
            .Should().OnlyContain(line => line.StartsWith("+ new ", StringComparison.Ordinal));
        lines[1].Should().Be("- old 0");
        lines[1 + changedLines].Should().Be("+ new 0");
        lines[^1].Should().Be("  end");
    }
}
