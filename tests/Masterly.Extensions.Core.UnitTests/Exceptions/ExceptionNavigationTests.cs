using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Exceptions;

public sealed class ExceptionNavigationTests
{
    [Fact]
    public void GetRootCause_WhenExceptionHasInnerChain_ShouldReturnTheInnermost()
    {
        // Arrange
        FormatException root = new FormatException("inner");
        Exception exception = new InvalidOperationException("outer", new InvalidCastException("middle", root));

        // Act
        Exception result = exception.GetRootCause();

        // Assert
        result.ShouldBeSameAs(root);
    }

    [Fact]
    public void GetRootCause_WhenExceptionHasNoInner_ShouldReturnItself()
    {
        // Arrange
        Exception exception = new InvalidOperationException("only");

        // Act
        Exception result = exception.GetRootCause();

        // Assert
        result.ShouldBeSameAs(exception);
    }

    [Fact]
    public void GetRootCause_WhenChainContainsAggregate_ShouldFollowItsFirstInnerException()
    {
        // Arrange
        TimeoutException root = new TimeoutException("deep");
        AggregateException aggregate = new AggregateException(
            new FormatException("first", root),
            new InvalidOperationException("second"));
        Exception exception = new InvalidOperationException("top", aggregate);

        // Act
        Exception result = exception.GetRootCause();

        // Assert
        result.ShouldBeSameAs(root);
    }

    [Fact]
    public void GetRootCause_WhenAggregateIsEmpty_ShouldReturnTheAggregate()
    {
        // Arrange
        AggregateException aggregate = new AggregateException();

        // Act
        Exception result = aggregate.GetRootCause();

        // Assert
        result.ShouldBeSameAs(aggregate);
    }

    [Fact]
    public void GetRootCause_WhenExceptionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Exception exception = null!;

        // Act
        Action act = () => exception.GetRootCause();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("exception");
    }

    [Fact]
    public void GetAllExceptions_WhenExceptionHasInnerChain_ShouldListOutermostFirst()
    {
        // Arrange
        FormatException inner = new FormatException("inner");
        InvalidCastException middle = new InvalidCastException("middle", inner);
        Exception exception = new InvalidOperationException("outer", middle);

        // Act
        IReadOnlyList<Exception> result = exception.GetAllExceptions();

        // Assert
        result.ShouldBe(new[] { exception, middle, inner });
    }

    [Fact]
    public void GetAllExceptions_WhenChainContainsAggregate_ShouldWalkEveryBranchDepthFirst()
    {
        // Arrange
        TimeoutException deep = new TimeoutException("c");
        InvalidOperationException first = new InvalidOperationException("a");
        FormatException second = new FormatException("b", deep);
        AggregateException aggregate = new AggregateException(first, second);
        Exception exception = new InvalidOperationException("top", aggregate);

        // Act
        IReadOnlyList<Exception> result = exception.GetAllExceptions();

        // Assert
        result.ShouldBe(new[] { exception, aggregate, first, second, deep });
    }

    [Fact]
    public void GetAllExceptions_WhenExceptionHasNoInner_ShouldReturnOnlyItself()
    {
        // Arrange
        Exception exception = new InvalidOperationException("only");

        // Act
        IReadOnlyList<Exception> result = exception.GetAllExceptions();

        // Assert
        result.ShouldHaveSingleItem().ShouldBeSameAs(exception);
    }

    [Fact]
    public void GetAllExceptions_WhenExceptionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Exception exception = null!;

        // Act
        Action act = () => exception.GetAllExceptions();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("exception");
    }

    [Fact]
    public void Rethrow_WhenCalled_ShouldThrowTheSameInstance()
    {
        // Arrange
        Exception stored = CatchFromHelper();

        // Act
        Action act = () => stored.Rethrow();

        // Assert
        Should.Throw<InvalidOperationException>(act).ShouldBeSameAs(stored);
    }

    [Fact]
    public void Rethrow_WhenCalled_ShouldKeepTheOriginalStackTrace()
    {
        // Arrange
        Exception stored = CatchFromHelper();

        // Act
        Action act = () => stored.Rethrow();

        // Assert
        Should.Throw<InvalidOperationException>(act).StackTrace.ShouldNotBeNull().ShouldContain(nameof(ThrowFromHelper), Case.Sensitive);
    }

    [Fact]
    public void Rethrow_WhenExceptionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Exception exception = null!;

        // Act
        Action act = () => exception.Rethrow();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("exception");
    }

    private static Exception CatchFromHelper()
    {
        try
        {
            ThrowFromHelper();
            return new InvalidOperationException("not thrown");
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowFromHelper()
    {
        throw new InvalidOperationException("boom");
    }
}
