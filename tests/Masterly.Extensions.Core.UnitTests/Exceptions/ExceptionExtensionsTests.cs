using System;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Exceptions;

public sealed class ExceptionExtensionsTests
{
    [Fact]
    public void GetAllMessages_WhenExceptionHasInnerChain_ShouldJoinMessagesOutermostFirst()
    {
        // Arrange
        Exception exception = new InvalidOperationException(
            "outer",
            new InvalidCastException("middle", new FormatException("inner")));

        // Act
        string result = exception.GetAllMessages();

        // Assert
        result.Should().Be("outer --> middle --> inner");
    }

    [Fact]
    public void GetAllMessages_WhenExceptionHasNoInner_ShouldReturnItsMessage()
    {
        // Arrange
        Exception exception = new InvalidOperationException("only");

        // Act
        string result = exception.GetAllMessages();

        // Assert
        result.Should().Be("only");
    }

    [Fact]
    public void GetAllMessages_WhenSeparatorGiven_ShouldUseIt()
    {
        // Arrange
        Exception exception = new InvalidOperationException("outer", new FormatException("inner"));

        // Act
        string result = exception.GetAllMessages(" | ");

        // Assert
        result.Should().Be("outer | inner");
    }

    [Fact]
    public void GetAllMessages_WhenChainContainsAggregate_ShouldIncludeEveryBranchButNotAggregateMessage()
    {
        // Arrange
        AggregateException aggregate = new AggregateException(
            "aggregate message",
            new InvalidOperationException("a"),
            new FormatException("b", new TimeoutException("c")));
        Exception exception = new InvalidOperationException("top", aggregate);

        // Act
        string result = exception.GetAllMessages();

        // Assert
        result.Should().Be("top --> a --> b --> c");
    }

    [Fact]
    public void GetAllMessages_WhenExceptionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Exception exception = null!;

        // Act
        Action act = () => exception.GetAllMessages();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("exception");
    }

    [Fact]
    public void GetAllMessages_WhenSeparatorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Exception exception = new InvalidOperationException("x");

        // Act
        Action act = () => exception.GetAllMessages(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("separator");
    }

    [Fact]
    public void FindInnerException_WhenExceptionItselfMatches_ShouldReturnIt()
    {
        // Arrange
        TimeoutException exception = new TimeoutException("self");

        // Act
        TimeoutException? result = exception.FindInnerException<TimeoutException>();

        // Assert
        result.Should().BeSameAs(exception);
    }

    [Fact]
    public void FindInnerException_WhenMatchIsNested_ShouldReturnFirstMatch()
    {
        // Arrange
        TimeoutException timeout = new TimeoutException("deep");
        Exception exception = new InvalidOperationException("outer", new FormatException("middle", timeout));

        // Act
        TimeoutException? result = exception.FindInnerException<TimeoutException>();

        // Assert
        result.Should().BeSameAs(timeout);
    }

    [Fact]
    public void FindInnerException_WhenMatchIsInsideAggregate_ShouldReturnIt()
    {
        // Arrange
        TimeoutException timeout = new TimeoutException("branch");
        AggregateException aggregate = new AggregateException(new FormatException("first"), timeout);

        // Act
        TimeoutException? result = aggregate.FindInnerException<TimeoutException>();

        // Assert
        result.Should().BeSameAs(timeout);
    }

    [Fact]
    public void FindInnerException_WhenSearchingForBaseType_ShouldReturnDerivedException()
    {
        // Arrange
        ArgumentNullException inner = new ArgumentNullException("name");
        Exception exception = new InvalidOperationException("outer", inner);

        // Act
        ArgumentException? result = exception.FindInnerException<ArgumentException>();

        // Assert
        result.Should().BeSameAs(inner);
    }

    [Fact]
    public void FindInnerException_WhenNoMatch_ShouldReturnNull()
    {
        // Arrange
        Exception exception = new InvalidOperationException("outer", new FormatException("inner"));

        // Act
        TimeoutException? result = exception.FindInnerException<TimeoutException>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void FindInnerException_WhenExceptionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Exception exception = null!;

        // Act
        Action act = () => exception.FindInnerException<TimeoutException>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("exception");
    }
}
