using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringKeyValueTests
{
    [Fact]
    public void ParseKeyValuePairs_WhenConnectionStringIsGiven_ShouldParseTrimmedPairs()
    {
        // Act
        IReadOnlyDictionary<string, string> result = "Server = db ; Database=app;".ParseKeyValuePairs();

        // Assert
        result.Should().Equal(new Dictionary<string, string> { ["Server"] = "db", ["Database"] = "app" });
    }

    [Fact]
    public void ParseKeyValuePairs_WhenKeysDifferInCase_ShouldFindThemCaseInsensitively()
    {
        // Act
        IReadOnlyDictionary<string, string> result = "Server=db".ParseKeyValuePairs();

        // Assert
        result["SERVER"].Should().Be("db");
    }

    [Fact]
    public void ParseKeyValuePairs_WhenSegmentHasNoSeparator_ShouldUseAnEmptyValue()
    {
        // Act
        IReadOnlyDictionary<string, string> result = "Trusted_Connection;Server=db".ParseKeyValuePairs();

        // Assert
        result["Trusted_Connection"].Should().BeEmpty();
    }

    [Fact]
    public void ParseKeyValuePairs_WhenKeyRepeats_ShouldKeepTheLastValue()
    {
        // Act
        IReadOnlyDictionary<string, string> result = "a=1;A=2".ParseKeyValuePairs();

        // Assert
        result.Should().HaveCount(1);
        result["a"].Should().Be("2");
    }

    [Fact]
    public void ParseKeyValuePairs_WhenValueContainsTheSeparator_ShouldSplitOnTheFirstOne()
    {
        // Act
        IReadOnlyDictionary<string, string> result = "Password=a=b=c".ParseKeyValuePairs();

        // Assert
        result["Password"].Should().Be("a=b=c");
    }

    [Fact]
    public void ParseKeyValuePairs_WhenTextIsEmptyOrOnlySeparators_ShouldReturnEmpty()
    {
        // Act
        IReadOnlyDictionary<string, string> empty = string.Empty.ParseKeyValuePairs();
        IReadOnlyDictionary<string, string> separators = ";; ;".ParseKeyValuePairs();

        // Assert
        empty.Should().BeEmpty();
        separators.Should().BeEmpty();
    }

    [Fact]
    public void ParseKeyValuePairs_WhenSeparatorsAreGiven_ShouldUseThem()
    {
        // Act
        IReadOnlyDictionary<string, string> result = "a:1, b:2".ParseKeyValuePairs(',', ':');

        // Assert
        result.Should().Equal(new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" });
    }

    [Fact]
    public void ParseKeyValuePairs_WhenSegmentHasNoKey_ShouldThrowFormatException()
    {
        // Act
        Action act = () => "=value".ParseKeyValuePairs();

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void ParseKeyValuePairs_WhenSeparatorsAreTheSame_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => "a=1".ParseKeyValuePairs('=', '=');

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("keyValueSeparator");
    }

    [Fact]
    public void ParseKeyValuePairs_WhenTextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        string text = null!;

        // Act
        Action act = () => text.ParseKeyValuePairs();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("text");
    }
}
