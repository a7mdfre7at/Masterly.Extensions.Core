using System;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class SemaphoreSlimExtensionsTests
{
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task LockAsync_WhenAcquiredAndDisposed_ShouldHoldThenReleaseTheSemaphore()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        int countInside;

        // Act
        using (await semaphore.LockAsync())
        {
            countInside = semaphore.CurrentCount;
        }

        // Assert
        countInside.ShouldBe(0);
        semaphore.CurrentCount.ShouldBe(1);
    }

    [Fact]
    public async Task LockAsync_WhenSemaphoreIsHeld_ShouldWaitUntilTheHolderDisposes()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        IDisposable firstHandle = await semaphore.LockAsync();
        Task<IDisposable> secondWaiter = semaphore.LockAsync();
        bool secondCompletedWhileHeld = secondWaiter.IsCompleted;

        // Act
        firstHandle.Dispose();
        using IDisposable secondHandle = await secondWaiter.WithTimeout(GenerousTimeout);

        // Assert
        secondCompletedWhileHeld.ShouldBeFalse();
        semaphore.CurrentCount.ShouldBe(0);
    }

    [Fact]
    public async Task LockAsync_WhenHandleIsDisposedTwice_ShouldReleaseOnlyOnce()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        IDisposable handle = await semaphore.LockAsync();
        handle.Dispose();

        // Act
        Action act = () => handle.Dispose();

        // Assert
        Should.NotThrow(act);
        semaphore.CurrentCount.ShouldBe(1);
    }

    [Fact]
    public async Task LockAsync_WhenStaleHandleIsDisposedAgain_ShouldNotReleaseTheNextHoldersLock()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        IDisposable firstHandle = await semaphore.LockAsync();
        firstHandle.Dispose();
        using IDisposable secondHandle = await semaphore.LockAsync();

        // Act
        firstHandle.Dispose();

        // Assert
        semaphore.CurrentCount.ShouldBe(0);
    }

    [Fact]
    public async Task LockAsync_WhenTokenIsAlreadyCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        using IDisposable holder = await semaphore.LockAsync();
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Func<Task> act = () => semaphore.LockAsync(cancelled);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact]
    public async Task LockAsync_WhenCancelledWhileWaiting_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        using IDisposable holder = await semaphore.LockAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<IDisposable> waiter = semaphore.LockAsync(cancellation.Token);

        // Act
        cancellation.Cancel();
        Func<Task> act = () => waiter.WithTimeout(GenerousTimeout);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
        semaphore.CurrentCount.ShouldBe(0);
    }

    [Fact]
    public void LockAsync_WhenSemaphoreIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        SemaphoreSlim semaphore = null!;

        // Act
        Action act = () => semaphore.LockAsync();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("semaphore");
    }

    [Fact]
    public void Lock_WhenAcquiredAndDisposed_ShouldHoldThenReleaseTheSemaphore()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        int countInside;

        // Act
        using (semaphore.Lock())
        {
            countInside = semaphore.CurrentCount;
        }

        // Assert
        countInside.ShouldBe(0);
        semaphore.CurrentCount.ShouldBe(1);
    }

    [Fact]
    public async Task Lock_WhenSemaphoreIsHeld_ShouldBlockUntilTheHolderDisposes()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        IDisposable firstHandle = semaphore.Lock();
        Task<IDisposable> secondWaiter = Task.Run(() => semaphore.Lock());
        bool secondCompletedWhileHeld = await CompletesWithinAsync(secondWaiter, TimeSpan.FromMilliseconds(50));

        // Act
        firstHandle.Dispose();
        using IDisposable secondHandle = await secondWaiter.WithTimeout(GenerousTimeout);

        // Assert
        secondCompletedWhileHeld.ShouldBeFalse();
        semaphore.CurrentCount.ShouldBe(0);
    }

    [Fact]
    public void Lock_WhenHandleIsDisposedTwice_ShouldReleaseOnlyOnce()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        IDisposable handle = semaphore.Lock();
        handle.Dispose();

        // Act
        Action act = () => handle.Dispose();

        // Assert
        Should.NotThrow(act);
        semaphore.CurrentCount.ShouldBe(1);
    }

    [Fact]
    public void Lock_WhenTokenIsAlreadyCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        using IDisposable holder = semaphore.Lock();
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Action act = () => semaphore.Lock(cancelled);

        // Assert
        Should.Throw<OperationCanceledException>(act);
    }

    [Fact]
    public void Lock_WhenSemaphoreIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        SemaphoreSlim semaphore = null!;

        // Act
        Action act = () => semaphore.Lock();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("semaphore");
    }

    private static async Task<bool> CompletesWithinAsync(Task task, TimeSpan timeout)
    {
        Task finished = await Task.WhenAny(task, Task.Delay(timeout));
        return finished == task;
    }
}
