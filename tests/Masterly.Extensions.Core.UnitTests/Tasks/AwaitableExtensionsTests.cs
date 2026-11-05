using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class AwaitableExtensionsTests
{
    private static readonly TimeSpan ShortDelay = TimeSpan.FromMilliseconds(40);
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task GetAwaiter_WhenAwaitingTimeSpan_ShouldCompleteAfterRoughlyTheDelay()
    {
        // Arrange
        Stopwatch stopwatch = Stopwatch.StartNew();

        // Act
        await ShortDelay;
        stopwatch.Stop();

        // Assert
        stopwatch.Elapsed.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(25));
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingZeroTimeSpan_ShouldComplete()
    {
        // Act
        Func<Task> act = async () => await TimeSpan.Zero;

        // Assert
        await Should.NotThrowAsync(act);
    }

    [Fact]
    public async Task GetAwaiter_WhenTimeSpanIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        TimeSpan negative = TimeSpan.FromMilliseconds(-5);

        // Act
        Func<Task> act = async () => await negative;

        // Assert
        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("delay");
    }

    [Fact]
    public async Task GetAwaiter_WhenTokenIsAlreadyCancelled_ShouldCompleteImmediately()
    {
        // Arrange
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Task waiting = AwaitTokenAsync(cancelled);
        await waiting;

        // Assert
        waiting.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenTokenIsCancelledLater_ShouldCompleteWithoutThrowing()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task waiting = AwaitTokenAsync(cancellation.Token);
        bool completedBeforeCancel = waiting.IsCompleted;

        // Act
        cancellation.Cancel();
        Func<Task> act = () => waiting.WithTimeout(GenerousTimeout);

        // Assert
        completedBeforeCancel.ShouldBeFalse();
        await Should.NotThrowAsync(act);
        waiting.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenTokenIsCancelledAfterDelay_ShouldComplete()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.CancelAfter(ShortDelay);

        // Act
        Func<Task> act = () => AwaitTokenAsync(cancellation.Token).WithTimeout(GenerousTimeout);

        // Assert
        await Should.NotThrowAsync(act);
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingSequenceOfTypedTasks_ShouldReturnResultsInOrder()
    {
        // Act
        int[] results = await new[] { 1, 2, 3 }.Select(async number =>
        {
            await Task.Yield();
            return number * 10;
        });

        // Assert
        results.ShouldBe(new[] { 10, 20, 30 });
    }

    [Fact]
    public async Task GetAwaiter_WhenTypedTasksCompleteInReverseOrder_ShouldReturnResultsInSequenceOrder()
    {
        // Arrange
        TaskCompletionSource<int>[] sources = Enumerable.Range(0, 3)
            .Select(_ => new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        Task<int[]> pending = AwaitAllAsync(sources.Select(source => source.Task));

        // Act
        sources[2].SetResult(3);
        sources[1].SetResult(2);
        sources[0].SetResult(1);
        int[] results = await pending.WithTimeout(GenerousTimeout);

        // Assert
        results.ShouldBe(new[] { 1, 2, 3 });
    }

    [Fact]
    public async Task GetAwaiter_WhenSequenceOfTypedTasksIsEmpty_ShouldReturnEmptyArray()
    {
        // Act
        int[] results = await Enumerable.Empty<Task<int>>();

        // Assert
        results.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetAwaiter_WhenATypedTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Task<int>[] tasks = { Task.FromResult(1), Task.FromException<int>(new InvalidOperationException("boom")) };

        // Act
        Func<Task> act = async () => await tasks;

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
    }

    [Fact]
    public async Task GetAwaiter_WhenSequenceOfTypedTasksIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Task<int>> tasks = null!;

        // Act
        Func<Task> act = async () => await tasks;

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("tasks");
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingSequenceOfPlainTasks_ShouldCompleteWhenAllComplete()
    {
        // Arrange
        TaskCompletionSource<bool> first = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> second = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Task pending = AwaitAllAsync(new Task[] { first.Task, second.Task });

        // Act
        first.SetResult(true);
        bool completedAfterFirst = pending.IsCompleted;
        second.SetResult(true);
        await pending.WithTimeout(GenerousTimeout);

        // Assert
        completedAfterFirst.ShouldBeFalse();
        pending.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenAPlainTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Task[] tasks = { Task.CompletedTask, Task.FromException(new InvalidOperationException("boom")) };

        // Act
        Func<Task> act = async () => await tasks;

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
    }

    [Fact]
    public async Task GetAwaiter_WhenSequenceOfPlainTasksIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Task> tasks = null!;

        // Act
        Func<Task> act = async () => await tasks;

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("tasks");
    }

    [Fact]
    public async Task GetAwaiter_WhenWaitHandleIsSetLater_ShouldCompleteAfterItIsSet()
    {
        // Arrange
        using ManualResetEvent ready = new ManualResetEvent(initialState: false);
        Task waiting = AwaitHandleAsync(ready);
        await Task.Delay(ShortDelay);
        bool completedBeforeSet = waiting.IsCompleted;

        // Act
        ready.Set();
        Func<Task> act = () => waiting.WithTimeout(GenerousTimeout);

        // Assert
        completedBeforeSet.ShouldBeFalse();
        await Should.NotThrowAsync(act);
    }

    [Fact]
    public async Task GetAwaiter_WhenWaitHandleIsAlreadySet_ShouldComplete()
    {
        // Arrange
        using ManualResetEvent ready = new ManualResetEvent(initialState: true);

        // Act
        Func<Task> act = () => AwaitHandleAsync(ready).WithTimeout(GenerousTimeout);

        // Assert
        await Should.NotThrowAsync(act);
    }

    [Fact]
    public async Task GetAwaiter_WhenAutoResetEventIsSet_ShouldCompleteAndConsumeTheSignal()
    {
        // Arrange
        using AutoResetEvent signal = new AutoResetEvent(initialState: false);
        Task waiting = AwaitHandleAsync(signal);

        // Act
        signal.Set();
        await waiting.WithTimeout(GenerousTimeout);

        // Assert
        signal.WaitOne(0).ShouldBeFalse();
    }

    [Fact]
    public async Task GetAwaiter_WhenWaitHandleIsAMutex_ShouldThrowArgumentException()
    {
        // Arrange
        using Mutex mutex = new Mutex(initiallyOwned: false);

        // Act
        Func<Task> act = () => AwaitHandleAsync(mutex);

        // Assert
        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("handle");
    }

    [Fact]
    public async Task GetAwaiter_WhenWaitHandleIsAMutex_ShouldLeaveTheMutexFreeForOtherThreads()
    {
        // Arrange
        using Mutex mutex = new Mutex(initiallyOwned: false);
        Func<Task> awaitMutex = () => AwaitHandleAsync(mutex);
        await Should.ThrowAsync<ArgumentException>(awaitMutex);

        // Act
        bool acquiredElsewhere = await Task.Run(() => AcquireAndRelease(mutex));

        // Assert
        acquiredElsewhere.ShouldBeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenAutoResetEventWasAlreadySet_ShouldNotConsumeALaterSignal()
    {
        // Arrange
        using AutoResetEvent signal = new AutoResetEvent(initialState: true);
        await AwaitHandleAsync(signal).WithTimeout(GenerousTimeout);

        // Act
        signal.Set();
        await Task.Delay(ShortDelay);

        // Assert
        signal.WaitOne(0).ShouldBeTrue();
    }

    [Fact]
    public void GetAwaiter_WhenWaitHandleIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        WaitHandle handle = null!;

        // Act
        Action act = () => handle.GetAwaiter();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handle");
    }

    private static async Task AwaitHandleAsync(WaitHandle handle)
    {
        await handle;
    }

    private static bool AcquireAndRelease(Mutex mutex)
    {
        bool acquired = mutex.WaitOne(GenerousTimeout);
        mutex.ReleaseMutex();
        return acquired;
    }

    private static async Task AwaitTokenAsync(CancellationToken cancellationToken)
    {
        await cancellationToken;
    }

    private static async Task<int[]> AwaitAllAsync(IEnumerable<Task<int>> tasks)
    {
        return await tasks;
    }

    private static async Task AwaitAllAsync(IEnumerable<Task> tasks)
    {
        await tasks;
    }
}
