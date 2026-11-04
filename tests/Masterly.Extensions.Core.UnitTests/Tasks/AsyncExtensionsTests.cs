using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class AsyncExtensionsTests
{
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task WithTimeout_WhenTaskCompletesInTime_ShouldComplete()
    {
        // Arrange
        Task task = Task.CompletedTask;

        // Act
        Func<Task> act = () => task.WithTimeout(GenerousTimeout);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task WithTimeout_WhenTaskIsTooSlow_ShouldThrowTimeoutException()
    {
        // Arrange
        Task neverCompletes = new TaskCompletionSource<bool>().Task;

        // Act
        Func<Task> act = () => neverCompletes.WithTimeout(ShortTimeout);

        // Assert
        await act.Should().ThrowAsync<TimeoutException>();
    }

    [Fact]
    public async Task WithTimeout_WhenTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Task failing = Task.FromException(new InvalidOperationException("boom"));

        // Act
        Func<Task> act = () => failing.WithTimeout(GenerousTimeout);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }

    [Fact]
    public async Task WithTimeout_WhenTokenIsCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        Task neverCompletes = new TaskCompletionSource<bool>().Task;
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Func<Task> act = () => neverCompletes.WithTimeout(GenerousTimeout, cancelled);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task WithTimeout_WhenTokenIsCancelledWhileWaiting_ShouldThrowOperationCanceledException()
    {
        // Arrange
        Task neverCompletes = new TaskCompletionSource<bool>().Task;
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task waiting = neverCompletes.WithTimeout(GenerousTimeout, cancellation.Token);

        // Act
        cancellation.Cancel();
        Func<Task> act = () => waiting;

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void WithTimeout_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task task = null!;

        // Act
        Action act = () => task.WithTimeout(GenerousTimeout);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Fact]
    public async Task WithTimeoutOfT_WhenTaskCompletesInTime_ShouldReturnResult()
    {
        // Arrange
        Task<int> task = Task.FromResult(42);

        // Act
        int result = await task.WithTimeout(GenerousTimeout);

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public async Task WithTimeoutOfT_WhenTaskCompletesLaterButInTime_ShouldReturnResult()
    {
        // Arrange
        TaskCompletionSource<string> source = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Task<string> waiting = source.Task.WithTimeout(GenerousTimeout);

        // Act
        source.SetResult("done");
        string result = await waiting;

        // Assert
        result.Should().Be("done");
    }

    [Fact]
    public async Task WithTimeoutOfT_WhenTaskIsTooSlow_ShouldThrowTimeoutException()
    {
        // Arrange
        Task<int> neverCompletes = new TaskCompletionSource<int>().Task;

        // Act
        Func<Task<int>> act = () => neverCompletes.WithTimeout(ShortTimeout);

        // Assert
        await act.Should().ThrowAsync<TimeoutException>();
    }

    [Fact]
    public async Task WithTimeoutOfT_WhenTokenIsCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        Task<int> neverCompletes = new TaskCompletionSource<int>().Task;
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Func<Task<int>> act = () => neverCompletes.WithTimeout(GenerousTimeout, cancelled);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void WithTimeoutOfT_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> task = null!;

        // Act
        Action act = () => task.WithTimeout(GenerousTimeout);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Fact]
    public async Task Forget_WhenTaskFaults_ShouldReportBaseException()
    {
        // Arrange
        InvalidOperationException failure = new InvalidOperationException("boom");
        TaskCompletionSource<Exception> reported = new TaskCompletionSource<Exception>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> work = new TaskCompletionSource<bool>();

        // Act
        work.Task.Forget(exception => reported.TrySetResult(exception));
        work.SetException(failure);
        Exception result = await reported.Task.WithTimeout(GenerousTimeout);

        // Assert
        result.Should().BeSameAs(failure);
    }

    [Fact]
    public void Forget_WhenTaskSucceeds_ShouldNotCallOnError()
    {
        // Arrange
        bool called = false;

        // Act
        Task.CompletedTask.Forget(_ => called = true);

        // Assert
        called.Should().BeFalse();
    }

    [Fact]
    public void Forget_WhenTaskIsCancelled_ShouldNotCallOnError()
    {
        // Arrange
        bool called = false;
        Task cancelled = Task.FromCanceled(new CancellationToken(canceled: true));

        // Act
        cancelled.Forget(_ => called = true);

        // Assert
        called.Should().BeFalse();
    }

    [Fact]
    public void Forget_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task task = null!;

        // Act
        Action act = () => task.Forget(_ => { });

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Fact]
    public void Forget_WhenOnErrorIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Task.CompletedTask.Forget(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("onError");
    }
}
