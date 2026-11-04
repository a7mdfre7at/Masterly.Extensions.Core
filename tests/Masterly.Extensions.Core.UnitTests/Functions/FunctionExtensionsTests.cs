using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Functions;

public sealed class FunctionExtensionsTests
{
    private static readonly TimeSpan DebounceDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan QuietPeriodCheck = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ThrottleInterval = TimeSpan.FromMilliseconds(150);

    // Timers can fire a few milliseconds early relative to a Stopwatch on some platforms.
    private static readonly TimeSpan TimerTolerance = TimeSpan.FromMilliseconds(30);

    [Fact]
    public void Memoize_WhenCalledRepeatedlyWithTheSameArgument_ShouldCallTheFunctionOncePerDistinctArgument()
    {
        // Arrange
        int calls = 0;
        Func<string, int> length = text =>
        {
            calls++;
            return text.Length;
        };
        Func<string, int> memoized = length.Memoize();

        // Act
        int[] results = { memoized("ab"), memoized("ab"), memoized("abc"), memoized("abc"), memoized("ab") };

        // Assert
        results.Should().Equal(2, 2, 3, 3, 2);
        calls.Should().Be(2);
    }

    [Fact]
    public void Memoize_WhenCalledAgain_ShouldReturnTheCachedResult()
    {
        // Arrange
        int calls = 0;
        Func<int, int> counter = _ => ++calls;
        Func<int, int> memoized = counter.Memoize();

        // Act
        int first = memoized(7);
        int second = memoized(7);

        // Assert
        first.Should().Be(1);
        second.Should().Be(1);
    }

    [Fact]
    public void Memoize_WhenArgumentIsNull_ShouldCallTheFunctionAndCacheTheResult()
    {
        // Arrange
        int calls = 0;
        Func<string?, int> length = text =>
        {
            calls++;
            return text?.Length ?? -1;
        };
        Func<string?, int> memoized = length.Memoize();

        // Act
        int[] results = { memoized(null), memoized(null), memoized("x") };

        // Assert
        results.Should().Equal(-1, -1, 1);
        calls.Should().Be(2);
    }

    [Fact]
    public void Memoize_WhenCalledFromManyThreads_ShouldReturnCorrectResults()
    {
        // Arrange
        int calls = 0;
        Func<int, int> twice = number =>
        {
            Interlocked.Increment(ref calls);
            return number * 2;
        };
        Func<int, int> memoized = twice.Memoize();
        int[] results = new int[1000];

        // Act
        Parallel.For(0, results.Length, index => results[index] = memoized(index % 10));

        // Assert
        results.Should().Equal(Enumerable.Range(0, 1000).Select(index => (index % 10) * 2));
        calls.Should().BeInRange(10, 1000);
    }

    [Fact]
    public async Task Memoize_WhenTwoThreadsRequestANewArgumentAtOnce_ShouldComputeItOnce()
    {
        // Arrange
        int calls = 0;
        using CountdownEvent bothEntered = new CountdownEvent(2);
        Func<int, int> slowIdentity = number =>
        {
            Interlocked.Increment(ref calls);
            bothEntered.Signal();
            bothEntered.Wait(TimeSpan.FromSeconds(1));
            return number;
        };
        Func<int, int> memoized = slowIdentity.Memoize();

        // Act
        int[] results = await Task.WhenAll(Task.Run(() => memoized(1)), Task.Run(() => memoized(1)));

        // Assert
        results.Should().Equal(1, 1);
        calls.Should().Be(1);
    }

    [Fact]
    public void Memoize_WhenFunctionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> function = null!;

        // Act
        Action act = () => function.Memoize();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("function");
    }

    [Fact]
    public void MemoizeTwoArguments_WhenCalledRepeatedly_ShouldCallTheFunctionOncePerDistinctPair()
    {
        // Arrange
        int calls = 0;
        Func<int, int, int> add = (first, second) =>
        {
            calls++;
            return first + second;
        };
        Func<int, int, int> memoized = add.Memoize();

        // Act
        int[] results = { memoized(1, 2), memoized(1, 2), memoized(2, 1), memoized(2, 1) };

        // Assert
        results.Should().Equal(3, 3, 3, 3);
        calls.Should().Be(2);
    }

    [Fact]
    public void MemoizeTwoArguments_WhenArgumentsAreNull_ShouldCacheTheResult()
    {
        // Arrange
        int calls = 0;
        Func<string?, string?, string> join = (first, second) =>
        {
            calls++;
            return $"{first}|{second}";
        };
        Func<string?, string?, string> memoized = join.Memoize();

        // Act
        string[] results = { memoized(null, "x"), memoized(null, "x"), memoized(null, null), memoized(null, null) };

        // Assert
        results.Should().Equal("|x", "|x", "|", "|");
        calls.Should().Be(2);
    }

    [Fact]
    public void MemoizeTwoArguments_WhenCalledFromManyThreads_ShouldReturnCorrectResults()
    {
        // Arrange
        Func<int, int, int> multiply = (first, second) => first * second;
        Func<int, int, int> memoized = multiply.Memoize();
        int[] results = new int[500];

        // Act
        Parallel.For(0, results.Length, index => results[index] = memoized(index % 5, 3));

        // Assert
        results.Should().Equal(Enumerable.Range(0, 500).Select(index => (index % 5) * 3));
    }

    [Fact]
    public void MemoizeTwoArguments_WhenFunctionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int, int> function = null!;

        // Act
        Action act = () => function.Memoize();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("function");
    }

    [Fact]
    public async Task Debounce_WhenCalledRapidly_ShouldRunTheActionOnceAfterTheQuietPeriod()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action debounced = probe.Action.Debounce(DebounceDelay);

        // Act
        CallRepeatedly(debounced, times: 10);
        bool ran = await probe.WaitForRunAsync(GenerousTimeout);
        await Task.Delay(QuietPeriodCheck);

        // Assert
        ran.Should().BeTrue();
        probe.Runs.Should().Be(1);
        GC.KeepAlive(debounced);
    }

    [Fact]
    public async Task Debounce_WhenCallsAreSeparatedByTheQuietPeriod_ShouldRunTheActionForEachBurst()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action debounced = probe.Action.Debounce(DebounceDelay);

        // Act
        CallRepeatedly(debounced, times: 3);
        bool firstRan = await probe.WaitForRunAsync(GenerousTimeout);
        CallRepeatedly(debounced, times: 3);
        bool secondRan = await probe.WaitForRunAsync(GenerousTimeout);

        // Assert
        firstRan.Should().BeTrue();
        secondRan.Should().BeTrue();
        probe.Runs.Should().Be(2);
        GC.KeepAlive(debounced);
    }

    [Fact]
    public void Debounce_WhenCalled_ShouldNotRunTheActionSynchronously()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action debounced = probe.Action.Debounce(TimeSpan.FromSeconds(1));

        // Act
        debounced();

        // Assert
        probe.Runs.Should().Be(0);
    }

    [Fact]
    public async Task Debounce_WhenDelayIsZero_ShouldStillRunTheAction()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action debounced = probe.Action.Debounce(TimeSpan.Zero);

        // Act
        debounced();
        bool ran = await probe.WaitForRunAsync(GenerousTimeout);

        // Assert
        ran.Should().BeTrue();
        GC.KeepAlive(debounced);
    }

    [Fact]
    public void Debounce_WhenDelayIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Action action = () => { };

        // Act
        Action act = () => action.Debounce(TimeSpan.FromMilliseconds(-1));

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("delay");
    }

    [Fact]
    public void Debounce_WhenActionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Action action = null!;

        // Act
        Action act = () => action.Debounce(DebounceDelay);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("action");
    }

    [Fact]
    public void Pipe_WhenCalled_ShouldReturnTheFunctionResult()
    {
        // Act
        int result = 5.Pipe(number => number * 2);

        // Assert
        result.Should().Be(10);
    }

    [Fact]
    public void Pipe_WhenChained_ShouldApplyFunctionsLeftToRight()
    {
        // Act
        string result = "  42 "
            .Pipe(text => text.Trim())
            .Pipe(text => int.Parse(text, CultureInfo.InvariantCulture))
            .Pipe(number => $"#{number + 1}");

        // Assert
        result.Should().Be("#43");
    }

    [Fact]
    public void Pipe_WhenValueIsNull_ShouldPassNullToTheFunction()
    {
        // Arrange
        string? value = null;

        // Act
        bool result = value.Pipe(text => text is null);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Pipe_WhenFunctionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> function = null!;

        // Act
        Action act = () => 5.Pipe(function);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("function");
    }

    [Fact]
    public void Tap_WhenCalled_ShouldReturnTheSameInstance()
    {
        // Arrange
        List<int> numbers = new List<int> { 1 };

        // Act
        List<int> result = numbers.Tap(list => list.Add(2));

        // Assert
        result.Should().BeSameAs(numbers);
        result.Should().Equal(1, 2);
    }

    [Fact]
    public void Tap_WhenCalled_ShouldInvokeTheActionOnceWithTheValue()
    {
        // Arrange
        List<string> seen = new List<string>();

        // Act
        string result = "order-1".Tap(seen.Add);

        // Assert
        result.Should().Be("order-1");
        seen.Should().Equal("order-1");
    }

    [Fact]
    public void Tap_WhenUsedInsideAPipeChain_ShouldNotChangeTheValue()
    {
        // Arrange
        int logged = 0;

        // Act
        int result = 3.Pipe(number => number * 3).Tap(number => logged = number).Pipe(number => number + 1);

        // Assert
        logged.Should().Be(9);
        result.Should().Be(10);
    }

    [Fact]
    public void Tap_WhenActionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Action<int> action = null!;

        // Act
        Action act = () => 5.Tap(action);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("action");
    }

    [Fact]
    public void Throttle_WhenCalledTheFirstTime_ShouldRunTheActionSynchronously()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action throttled = probe.Action.Throttle(TimeSpan.FromSeconds(10));

        // Act
        throttled();

        // Assert
        probe.Runs.Should().Be(1);
    }

    [Fact]
    public async Task Throttle_WhenCalledInABurst_ShouldRunOnceNowAndOnceMoreAfterTheInterval()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action throttled = probe.Action.Throttle(ThrottleInterval);
        Stopwatch stopwatch = Stopwatch.StartNew();

        // Act
        CallRepeatedly(throttled, times: 10);
        int runsRightAfterBurst = probe.Runs;
        bool leadingRan = await probe.WaitForRunAsync(GenerousTimeout);
        bool trailingRan = await probe.WaitForRunAsync(GenerousTimeout);
        TimeSpan trailingAfter = stopwatch.Elapsed;
        await Task.Delay(ThrottleInterval + QuietPeriodCheck);

        // Assert
        runsRightAfterBurst.Should().Be(1);
        leadingRan.Should().BeTrue();
        trailingRan.Should().BeTrue();
        trailingAfter.Should().BeGreaterThanOrEqualTo(ThrottleInterval - TimerTolerance);
        probe.Runs.Should().Be(2);
        GC.KeepAlive(throttled);
    }

    [Fact]
    public async Task Throttle_WhenCallsAreSpacedWiderThanTheInterval_ShouldRunEachCallImmediately()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action throttled = probe.Action.Throttle(TimeSpan.FromMilliseconds(20));

        // Act
        throttled();
        int runsAfterFirst = probe.Runs;
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        throttled();
        int runsAfterSecond = probe.Runs;
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        throttled();
        int runsAfterThird = probe.Runs;
        await Task.Delay(QuietPeriodCheck);

        // Assert
        runsAfterFirst.Should().Be(1);
        runsAfterSecond.Should().Be(2);
        runsAfterThird.Should().Be(3);
        probe.Runs.Should().Be(3);
        GC.KeepAlive(throttled);
    }

    [Fact]
    public void Throttle_WhenIntervalIsZero_ShouldRunEveryCallImmediately()
    {
        // Arrange
        DebounceProbe probe = new DebounceProbe();
        Action throttled = probe.Action.Throttle(TimeSpan.Zero);

        // Act
        CallRepeatedly(throttled, times: 3);

        // Assert
        probe.Runs.Should().Be(3);
    }

    [Fact]
    public void Throttle_WhenIntervalIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Action action = () => { };

        // Act
        Action act = () => action.Throttle(TimeSpan.FromMilliseconds(-1));

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("interval");
    }

    [Fact]
    public void Throttle_WhenActionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Action action = null!;

        // Act
        Action act = () => action.Throttle(TimeSpan.FromSeconds(1));

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("action");
    }

    private static void CallRepeatedly(Action action, int times)
    {
        for (int call = 0; call < times; call++)
        {
            action();
        }
    }

    /// <summary>
    /// Counts runs of a debounced or throttled action and lets a test wait for each run without sleeping.
    /// </summary>
    private sealed class DebounceProbe
    {
        private readonly SemaphoreSlim _ran = new SemaphoreSlim(0);
        private int _runs;

        public DebounceProbe()
        {
            Action = () =>
            {
                Interlocked.Increment(ref _runs);
                _ran.Release();
            };
        }

        public Action Action { get; }

        public int Runs => Volatile.Read(ref _runs);

        public Task<bool> WaitForRunAsync(TimeSpan timeout)
        {
            return _ran.WaitAsync(timeout);
        }
    }
}
