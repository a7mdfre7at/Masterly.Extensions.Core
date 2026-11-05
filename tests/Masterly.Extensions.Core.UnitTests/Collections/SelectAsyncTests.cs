using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class SelectAsyncTests
{
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task SelectAsync_WhenLaterItemsFinishFirst_ShouldReturnResultsInInputOrder()
    {
        // Arrange
        TaskCompletionSource<string>[] sources = Enumerable.Range(0, 4)
            .Select(_ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        Task<string[]> pending = Enumerable.Range(0, 4).SelectAsync(index => sources[index].Task, maxConcurrency: 4);

        // Act
        sources[3].SetResult("d");
        sources[2].SetResult("c");
        sources[1].SetResult("b");
        sources[0].SetResult("a");
        string[] results = await pending.WithTimeout(GenerousTimeout);

        // Assert
        results.ShouldBe(new[] { "a", "b", "c", "d" });
    }

    [Fact]
    public async Task SelectAsync_WhenItemsTakeVaryingTime_ShouldReturnResultsInInputOrder()
    {
        // Arrange
        int[] delaysInMilliseconds = { 30, 1, 20, 5, 10 };

        // Act
        int[] results = await delaysInMilliseconds.SelectAsync(
            async delay =>
            {
                await Task.Delay(delay);
                return delay;
            },
            maxConcurrency: 3);

        // Assert
        results.ShouldBe(new[] { 30, 1, 20, 5, 10 });
    }

    [Fact]
    public async Task SelectAsync_WhenManyItemsRun_ShouldNeverExceedMaxConcurrency()
    {
        // Arrange
        ConcurrencyProbe probe = new ConcurrencyProbe();

        // Act
        int[] results = await Enumerable.Range(0, 30).SelectAsync(
            async item =>
            {
                probe.Enter();
                await Task.Delay(1);
                probe.Exit();
                return item * 2;
            },
            maxConcurrency: 3);

        // Assert
        probe.Peak.ShouldBeInRange(1, 3);
        results.ShouldBe(Enumerable.Range(0, 30).Select(item => item * 2));
    }

    [Fact]
    public async Task SelectAsync_WhenStarted_ShouldStartExactlyMaxConcurrencyOperationsAtOnce()
    {
        // Arrange
        TaskCompletionSource<bool> gate = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        int started = 0;
        Task<int[]> pending = Enumerable.Range(0, 5).SelectAsync(
            async item =>
            {
                Interlocked.Increment(ref started);
                await gate.Task;
                return item;
            },
            maxConcurrency: 3);
        int startedBeforeRelease = Volatile.Read(ref started);

        // Act
        gate.SetResult(true);
        int[] results = await pending.WithTimeout(GenerousTimeout);

        // Assert
        startedBeforeRelease.ShouldBe(3);
        results.ShouldBe(new[] { 0, 1, 2, 3, 4 });
    }

    [Fact]
    public async Task SelectAsync_WhenSourceIsEmpty_ShouldReturnEmptyArrayWithoutCallingSelector()
    {
        // Arrange
        int calls = 0;

        // Act
        int[] results = await Array.Empty<int>().SelectAsync(
            item =>
            {
                calls++;
                return Task.FromResult(item);
            },
            maxConcurrency: 2);

        // Assert
        results.ShouldBeEmpty();
        calls.ShouldBe(0);
    }

    [Fact]
    public async Task SelectAsync_WhenMaxConcurrencyExceedsItemCount_ShouldProcessEveryItem()
    {
        // Act
        int[] results = await new[] { 1, 2 }.SelectAsync(item => Task.FromResult(item * 10), maxConcurrency: 50);

        // Assert
        results.ShouldBe(new[] { 10, 20 });
    }

    [Fact]
    public async Task SelectAsync_WhenSourceIsEnumerated_ShouldEnumerateItOnce()
    {
        // Arrange
        int enumerations = 0;
        IEnumerable<int> source = CountEnumerations(() => enumerations++, 1, 2, 3);

        // Act
        await source.SelectAsync(item => Task.FromResult(item), maxConcurrency: 2);

        // Assert
        enumerations.ShouldBe(1);
    }

    [Fact]
    public async Task SelectAsync_WhenAnItemFails_ShouldRethrowItsExceptionAndNotStartLaterItems()
    {
        // Arrange
        int started = 0;

        // Act
        Func<Task> act = () => Enumerable.Range(0, 5).SelectAsync(
            async item =>
            {
                started++;
                await Task.Yield();
                return item == 1 ? throw new InvalidOperationException("item 1 failed") : item;
            },
            maxConcurrency: 1);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("item 1 failed");
        started.ShouldBe(2);
    }

    [Fact]
    public async Task SelectAsync_WhenAnItemFailsWhileOthersRun_ShouldRethrowTheFailureNotTheCancellation()
    {
        // Arrange
        TaskCompletionSource<bool> slowItemStarted = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken slowItemToken = default;
        Func<int, CancellationToken, Task<int>> selector = async (item, token) =>
        {
            slowItemToken = token;
            slowItemStarted.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return item;
        };
        Func<int, CancellationToken, Task<int>> failingSelector = async (item, token) =>
        {
            await slowItemStarted.Task;
            throw new InvalidOperationException("boom");
        };
        Func<int, CancellationToken, Task<int>>[] selectors = { selector, failingSelector };

        // Act
        Func<Task> act = () => new[] { 0, 1 }
            .SelectAsync((item, token) => selectors[item](item, token), maxConcurrency: 2, CancellationToken.None)
            .WithTimeout(GenerousTimeout);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
        slowItemToken.IsCancellationRequested.ShouldBeTrue();
    }

    [Fact]
    public async Task SelectAsync_WhenTokenIsAlreadyCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        int calls = 0;
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Func<Task> act = () => new[] { 1, 2, 3 }.SelectAsync(
            (item, _) =>
            {
                calls++;
                return Task.FromResult(item);
            },
            maxConcurrency: 2,
            cancelled);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
        calls.ShouldBe(0);
    }

    [Fact]
    public async Task SelectAsync_WhenCancelledWhileRunning_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        TaskCompletionSource<bool> firstStarted = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int[]> pending = new[] { 1, 2, 3 }.SelectAsync(
            async (item, token) =>
            {
                firstStarted.TrySetResult(true);
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return item;
            },
            maxConcurrency: 1,
            cancellation.Token);
        await firstStarted.Task.WithTimeout(GenerousTimeout);

        // Act
        cancellation.Cancel();
        Func<Task> act = () => pending.WithTimeout(GenerousTimeout);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SelectAsync_WhenMaxConcurrencyIsBelowOne_ShouldThrowArgumentOutOfRangeException(int maxConcurrency)
    {
        // Act
        Action act = () => new[] { 1 }.SelectAsync(item => Task.FromResult(item), maxConcurrency);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxConcurrency");
    }

    [Fact]
    public void SelectAsyncWithToken_WhenMaxConcurrencyIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Act
        Action act = () => new[] { 1 }.SelectAsync((item, _) => Task.FromResult(item), 0, CancellationToken.None);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxConcurrency");
    }

    [Fact]
    public void SelectAsync_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.SelectAsync(item => Task.FromResult(item), maxConcurrency: 1);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void SelectAsync_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, Task<int>> selector = null!;

        // Act
        Action act = () => new[] { 1 }.SelectAsync(selector, maxConcurrency: 1);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("selector");
    }

    [Fact]
    public void SelectAsyncWithToken_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.SelectAsync((item, _) => Task.FromResult(item), 1, CancellationToken.None);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void SelectAsyncWithToken_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, CancellationToken, Task<int>> selector = null!;

        // Act
        Action act = () => new[] { 1 }.SelectAsync(selector, 1, CancellationToken.None);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("selector");
    }

    private static IEnumerable<int> CountEnumerations(Action onEnumerate, params int[] items)
    {
        onEnumerate();
        foreach (int item in items)
        {
            yield return item;
        }
    }

    /// <summary>
    /// Tracks how many operations run at the same time and the highest count seen.
    /// </summary>
    private sealed class ConcurrencyProbe
    {
        private int _running;
        private int _peak;

        public int Peak => Volatile.Read(ref _peak);

        public void Enter()
        {
            int running = Interlocked.Increment(ref _running);
            int peak = Volatile.Read(ref _peak);
            while (running > peak)
            {
                int observed = Interlocked.CompareExchange(ref _peak, running, peak);
                if (observed == peak)
                {
                    return;
                }

                peak = observed;
            }
        }

        public void Exit()
        {
            Interlocked.Decrement(ref _running);
        }
    }
}
