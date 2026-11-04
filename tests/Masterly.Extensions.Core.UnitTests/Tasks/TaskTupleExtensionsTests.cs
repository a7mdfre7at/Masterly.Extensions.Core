using System;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class TaskTupleExtensionsTests
{
    [Fact]
    public async Task GetAwaiter_WhenAwaitingTwoTasks_ShouldReturnBothResults()
    {
        // Act
        (int number, string text) = await (Task.FromResult(1), Task.FromResult("x"));

        // Assert
        number.Should().Be(1);
        text.Should().Be("x");
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingThreeTasks_ShouldReturnAllResults()
    {
        // Act
        (int number, string text, bool flag) = await (Task.FromResult(1), Task.FromResult("x"), Task.FromResult(true));

        // Assert
        number.Should().Be(1);
        text.Should().Be("x");
        flag.Should().BeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingFourTasks_ShouldReturnAllResults()
    {
        // Act
        (int number, string text, bool flag, double ratio) = await (
            Task.FromResult(1),
            Task.FromResult("x"),
            Task.FromResult(true),
            Task.FromResult(0.5));

        // Assert
        number.Should().Be(1);
        text.Should().Be("x");
        flag.Should().BeTrue();
        ratio.Should().Be(0.5);
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingFiveTasks_ShouldReturnAllResults()
    {
        // Act
        (int number, string text, bool flag, double ratio, char letter) = await (
            Task.FromResult(1),
            Task.FromResult("x"),
            Task.FromResult(true),
            Task.FromResult(0.5),
            Task.FromResult('z'));

        // Assert
        number.Should().Be(1);
        text.Should().Be("x");
        flag.Should().BeTrue();
        ratio.Should().Be(0.5);
        letter.Should().Be('z');
    }

    [Fact]
    public async Task GetAwaiter_WhenTasksCompleteInReverseOrder_ShouldRunConcurrentlyAndReturnResultsInTupleOrder()
    {
        // Arrange
        TaskCompletionSource<int> first = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<int> second = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Task<(int First, int Second)> pending = AwaitPairAsync(first.Task, second.Task);

        // Act
        second.SetResult(2);
        first.SetResult(1);
        (int firstResult, int secondResult) = await pending;

        // Assert
        firstResult.Should().Be(1);
        secondResult.Should().Be(2);
    }

    [Fact]
    public async Task GetAwaiter_WhenOneTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Task<int> succeeding = Task.FromResult(1);
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));

        // Act
        Func<Task> act = async () => await (succeeding, failing);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }

    [Fact]
    public async Task GetAwaiter_WhenATypedTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> missing = null!;

        // Act
        Func<Task> act = async () => await (missing, Task.FromResult(1));

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("tasks");
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingTwoPlainTasks_ShouldCompleteWhenBothComplete()
    {
        // Arrange
        TaskCompletionSource<bool> first = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> second = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Task pending = AwaitPlainPairAsync(first.Task, second.Task);

        // Act
        second.SetResult(true);
        first.SetResult(true);
        await pending;

        // Assert
        pending.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingThreePlainTasks_ShouldComplete()
    {
        // Arrange
        Task first = Task.CompletedTask;
        Task second = Task.Delay(1);
        Task third = Task.CompletedTask;

        // Act
        await (first, second, third);

        // Assert
        second.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingFourPlainTasks_ShouldComplete()
    {
        // Arrange
        Task first = Task.CompletedTask;
        Task second = Task.CompletedTask;
        Task third = Task.Delay(1);
        Task fourth = Task.CompletedTask;

        // Act
        await (first, second, third, fourth);

        // Assert
        third.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenAwaitingFivePlainTasks_ShouldComplete()
    {
        // Arrange
        Task first = Task.CompletedTask;
        Task second = Task.CompletedTask;
        Task third = Task.CompletedTask;
        Task fourth = Task.CompletedTask;
        Task fifth = Task.Delay(1);

        // Act
        await (first, second, third, fourth, fifth);

        // Assert
        fifth.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenAPlainTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Task succeeding = Task.CompletedTask;
        Task failing = Task.FromException(new InvalidOperationException("boom"));

        // Act
        Func<Task> act = async () => await (succeeding, failing);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }

    [Fact]
    public async Task GetAwaiter_WhenAPlainTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task succeeding = Task.CompletedTask;
        Task missing = null!;

        // Act
        Func<Task> act = async () => await (succeeding, missing);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("tasks");
    }

    private static async Task<(int First, int Second)> AwaitPairAsync(Task<int> first, Task<int> second)
    {
        return await (first, second);
    }

    private static async Task AwaitPlainPairAsync(Task first, Task second)
    {
        await (first, second);
    }
}
