using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class AwaitableResourcesTests
{
    [Fact]
    public async Task GetAwaiter_WhenAwaitingSemaphore_ShouldHoldItInsideUsingAndReleaseAfter()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);
        int countInside;

        // Act
        using (await semaphore)
        {
            countInside = semaphore.CurrentCount;
        }

        // Assert
        countInside.Should().Be(0);
        semaphore.CurrentCount.Should().Be(1);
    }

    [Fact]
    public async Task GetAwaiter_WhenHandleIsDisposedTwice_ShouldReleaseOnce()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);

        // Act
        IDisposable handle = await semaphore;
        handle.Dispose();
        handle.Dispose();

        // Assert
        semaphore.CurrentCount.Should().Be(1);
    }

    [Fact]
    public async Task GetAwaiter_WhenSemaphoreIsHeld_ShouldWaitUntilItIsReleased()
    {
        // Arrange
        using SemaphoreSlim semaphore = new SemaphoreSlim(0, 1);

        // Act
        Task<IDisposable> waiting = Task.Run(async () => await semaphore);
        bool completedBeforeRelease = waiting.IsCompleted;
        semaphore.Release();
        using IDisposable handle = await waiting;

        // Assert
        completedBeforeRelease.Should().BeFalse();
        semaphore.CurrentCount.Should().Be(0);
    }

    [Fact]
    public async Task GetAwaiter_WhenSemaphoreIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        SemaphoreSlim semaphore = null!;

        // Act
        Func<Task> act = async () => await semaphore;

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("semaphore");
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingAsyncEnumerable_ShouldReturnEveryItemInOrder()
    {
        // Act
        List<int> all = await Produce(3);

        // Assert
        all.Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task GetAwaiter_WhenAsyncEnumerableIsEmpty_ShouldReturnAnEmptyList()
    {
        // Act
        List<int> all = await Produce(0);

        // Assert
        all.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAwaiter_WhenAsyncEnumerableIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IAsyncEnumerable<int> source = null!;

        // Act
        Func<Task> act = async () => await source;

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("source");
    }

    private static async IAsyncEnumerable<int> Produce(int count)
    {
        for (int i = 1; i <= count; i++)
        {
            await Task.Yield();
            yield return i;
        }
    }
}
