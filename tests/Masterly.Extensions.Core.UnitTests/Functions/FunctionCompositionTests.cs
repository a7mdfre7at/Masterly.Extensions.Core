using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Functions;

public sealed class FunctionCompositionTests
{
    [Fact]
    public void Once_WhenActionIsCalledRepeatedly_ShouldRunItOnce()
    {
        // Arrange
        int runs = 0;
        Action increment = () => runs++;
        Action once = increment.Once();

        // Act
        once();
        once();
        once();

        // Assert
        runs.Should().Be(1);
    }

    [Fact]
    public void Once_WhenActionIsCalledFromManyThreads_ShouldRunItOnce()
    {
        // Arrange
        int runs = 0;
        Action increment = () => Interlocked.Increment(ref runs);
        Action once = increment.Once();

        // Act
        Parallel.For(0, 200, _ => once());

        // Assert
        runs.Should().Be(1);
    }

    [Fact]
    public void Once_WhenActionThrows_ShouldRunItAgainOnTheNextCall()
    {
        // Arrange
        int runs = 0;
        Action failsFirst = () =>
        {
            runs++;
            if (runs == 1)
            {
                throw new InvalidOperationException("first");
            }
        };
        Action once = failsFirst.Once();

        // Act
        Action firstCall = () => once();
        firstCall.Should().Throw<InvalidOperationException>().WithMessage("first");
        once();
        once();

        // Assert
        runs.Should().Be(2);
    }

    [Fact]
    public void Once_WhenActionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Action action = null!;

        // Act
        Action act = () => action.Once();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("action");
    }

    [Fact]
    public void Once_WhenFunctionIsCalledRepeatedly_ShouldReturnTheCachedResult()
    {
        // Arrange
        int runs = 0;
        Func<int> next = () => ++runs;
        Func<int> once = next.Once();

        // Act
        int[] results = { once(), once(), once() };

        // Assert
        results.Should().Equal(1, 1, 1);
        runs.Should().Be(1);
    }

    [Fact]
    public async Task Once_WhenTwoThreadsCallTheFunctionAtOnce_ShouldShareOneRun()
    {
        // Arrange
        int runs = 0;
        using CountdownEvent bothEntered = new CountdownEvent(2);
        Func<int> slow = () =>
        {
            Interlocked.Increment(ref runs);
            bothEntered.Signal();
            bothEntered.Wait(TimeSpan.FromMilliseconds(50));
            return 7;
        };
        Func<int> once = slow.Once();

        // Act
        int[] results = await Task.WhenAll(Task.Run(once), Task.Run(once));

        // Assert
        results.Should().Equal(7, 7);
        runs.Should().Be(1);
    }

    [Fact]
    public void Once_WhenFunctionThrows_ShouldNotCacheAndRunAgain()
    {
        // Arrange
        int runs = 0;
        Func<int> failsFirst = () =>
        {
            runs++;
            return runs == 1 ? throw new InvalidOperationException("first") : runs;
        };
        Func<int> once = failsFirst.Once();

        // Act
        Action firstCall = () => once();
        firstCall.Should().Throw<InvalidOperationException>();
        int second = once();
        int third = once();

        // Assert
        second.Should().Be(2);
        third.Should().Be(2);
        runs.Should().Be(2);
    }

    [Fact]
    public void Once_WhenFunctionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int> function = null!;

        // Act
        Action act = () => function.Once();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("function");
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void Negate_WhenCalled_ShouldReturnTheOppositeResult(int value, bool expected)
    {
        // Arrange
        Func<int, bool> isEven = number => number % 2 == 0;

        // Act
        bool result = isEven.Negate()(value);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Negate_WhenUsedInWhere_ShouldKeepTheItemsThatFailThePredicate()
    {
        // Arrange
        Func<int, bool> isEven = number => number % 2 == 0;
        IEnumerable<int> numbers = Enumerable.Range(1, 6);

        // Act
        IEnumerable<int> odds = numbers.Where(isEven.Negate());

        // Assert
        odds.Should().Equal(1, 3, 5);
    }

    [Fact]
    public void Negate_WhenPredicateIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, bool> predicate = null!;

        // Act
        Action act = () => predicate.Negate();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("predicate");
    }

    [Fact]
    public void Compose_WhenCalled_ShouldApplyFirstThenSecond()
    {
        // Arrange
        Func<int, int> addOne = number => number + 1;
        Func<int, int> twice = number => number * 2;

        // Act
        int result = addOne.Compose(twice)(3);

        // Assert
        result.Should().Be(8);
    }

    [Fact]
    public void Compose_WhenTypesDiffer_ShouldPassTheIntermediateValueAlong()
    {
        // Arrange
        Func<string, int> length = text => text.Length;
        Func<int, string> describe = number => $"{number} chars";

        // Act
        Func<string, string> describeLength = length.Compose(describe);

        // Assert
        describeLength("abcd").Should().Be("4 chars");
    }

    [Fact]
    public void Compose_WhenFirstIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> first = null!;
        Func<int, int> second = number => number;

        // Act
        Action act = () => first.Compose(second);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("first");
    }

    [Fact]
    public void Compose_WhenSecondIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> first = number => number;
        Func<int, int> second = null!;

        // Act
        Action act = () => first.Compose(second);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("second");
    }
}
