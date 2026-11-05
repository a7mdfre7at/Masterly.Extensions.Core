using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class AwaitableTimersTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(15);

    // Timers can fire a few milliseconds early relative to a Stopwatch on some platforms.
    private static readonly TimeSpan TimerTolerance = TimeSpan.FromMilliseconds(10);

    [Fact]
    public async Task GetAwaiter_WhenAwaitingLazyTask_ShouldStartItOnFirstAwaitAndShareIt()
    {
        // Arrange
        int starts = 0;
        Lazy<Task<int>> lazy = new Lazy<Task<int>>(() =>
        {
            starts++;
            return Task.FromResult(42);
        });
        bool createdBeforeAwait = lazy.IsValueCreated;

        // Act
        int first = await lazy;
        int second = await lazy;

        // Assert
        createdBeforeAwait.ShouldBeFalse();
        first.ShouldBe(42);
        second.ShouldBe(42);
        starts.ShouldBe(1);
    }

    [Fact]
    public async Task GetAwaiter_WhenLazyTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Lazy<Task<int>> lazy = new Lazy<Task<int>>(
            () => Task.FromException<int>(new InvalidOperationException("boom")));

        // Act
        Func<Task> act = async () => await lazy;

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingPlainLazyTask_ShouldRunItOnce()
    {
        // Arrange
        int starts = 0;
        Lazy<Task> lazy = new Lazy<Task>(() =>
        {
            starts++;
            return Task.CompletedTask;
        });

        // Act
        await lazy;
        await lazy;

        // Assert
        starts.ShouldBe(1);
    }

    [Fact]
    public async Task GetAwaiter_WhenLazyTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Lazy<Task<int>> lazy = null!;

        // Act
        Func<Task> act = async () => await lazy;

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("lazyTask");
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenIteratingATimeSpan_ShouldTickEveryIntervalUntilBreak()
    {
        // Arrange
        List<long> ticks = new List<long>();
        Stopwatch stopwatch = Stopwatch.StartNew();

        // Act
        await foreach (long tick in Interval)
        {
            ticks.Add(tick);
            if (ticks.Count == 3)
            {
                break;
            }
        }

        stopwatch.Stop();

        // Assert
        ticks.ShouldBe(new long[] { 1, 2, 3 });
        stopwatch.Elapsed.ShouldBeGreaterThanOrEqualTo(Interval + Interval - TimerTolerance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-500)]
    public void GetAsyncEnumerator_WhenIntervalIsNotPositive_ShouldThrowArgumentOutOfRangeExceptionAtCallTime(
        int milliseconds)
    {
        // Arrange
        TimeSpan interval = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        Action act = () => interval.GetAsyncEnumerator();

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Fact]
    public void Every_WhenIntervalIsInfinite_ShouldThrowArgumentOutOfRangeExceptionAtCallTime()
    {
        // Act
        Action act = () => Timeout.InfiniteTimeSpan.Every();

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Fact]
    public void Every_WhenIntervalIsLongerThanATimerAllows_ShouldThrowArgumentOutOfRangeExceptionAtCallTime()
    {
        // Arrange
        TimeSpan interval = TimeSpan.FromDays(30);

        // Act
        Action act = () => interval.Every(CancellationToken.None);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("interval");
    }

    [Fact]
    public async Task Every_WhenNotCancelled_ShouldYieldConsecutiveTickNumbers()
    {
        // Arrange
        List<long> ticks = new List<long>();

        // Act
        await foreach (long tick in Interval.Every())
        {
            ticks.Add(tick);
            if (ticks.Count == 2)
            {
                break;
            }
        }

        // Assert
        ticks.ShouldBe(new long[] { 1, 2 });
    }

    [Fact]
    public async Task Every_WhenTokenIsCancelledDuringTheLoop_ShouldEndWithoutThrowing()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        List<long> ticks = new List<long>();

        // Act
        Func<Task> act = async () =>
        {
            await foreach (long tick in Interval.Every(cancellation.Token))
            {
                ticks.Add(tick);
                if (ticks.Count == 2)
                {
                    cancellation.Cancel();
                }
            }
        };

        // Assert
        await Should.NotThrowAsync(act);
        ticks.ShouldBe(new long[] { 1, 2 });
    }

    [Fact]
    public async Task Every_WhenTokenIsAlreadyCancelled_ShouldYieldNothing()
    {
        // Arrange
        CancellationToken cancelled = new CancellationToken(canceled: true);
        List<long> ticks = new List<long>();

        // Act
        await foreach (long tick in Interval.Every(cancelled))
        {
            ticks.Add(tick);
        }

        // Assert
        ticks.ShouldBeEmpty();
    }

    [Fact]
    public async Task Every_WhenCancelledThroughWithCancellation_ShouldEndWithoutThrowing()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        List<long> ticks = new List<long>();

        // Act
        Func<Task> act = async () =>
        {
            await foreach (long tick in Interval.Every().WithCancellation(cancellation.Token))
            {
                ticks.Add(tick);
                cancellation.Cancel();
            }
        };

        // Assert
        await Should.NotThrowAsync(act);
        ticks.ShouldBe(new long[] { 1 });
    }
}
