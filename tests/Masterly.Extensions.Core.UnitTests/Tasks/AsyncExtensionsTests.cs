using System;
using System.Collections.Generic;
using System.Linq;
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

    [Fact]
    public async Task TimedOfT_WhenTaskCompletesAfterDelay_ShouldReturnResultAndElapsedTime()
    {
        // Act
        (int result, TimeSpan elapsed) = await DelayedValueAsync(42, TimeSpan.FromMilliseconds(40)).Timed();

        // Assert
        result.Should().Be(42);
        elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(25));
    }

    [Fact]
    public async Task TimedOfT_WhenTaskIsAlreadyComplete_ShouldReturnResultAndNonNegativeElapsedTime()
    {
        // Act
        (string result, TimeSpan elapsed) = await Task.FromResult("done").Timed();

        // Assert
        result.Should().Be("done");
        elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    [Fact]
    public async Task TimedOfT_WhenTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));

        // Act
        Func<Task> act = () => failing.Timed();

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }

    [Fact]
    public void TimedOfT_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> task = null!;

        // Act
        Action act = () => task.Timed();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Fact]
    public async Task Timed_WhenTaskCompletesAfterDelay_ShouldReturnElapsedTime()
    {
        // Act
        TimeSpan elapsed = await Task.Delay(TimeSpan.FromMilliseconds(40)).Timed();

        // Assert
        elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(25));
    }

    [Fact]
    public async Task Timed_WhenTaskIsAlreadyComplete_ShouldReturnNonNegativeElapsedTime()
    {
        // Act
        TimeSpan elapsed = await Task.CompletedTask.Timed();

        // Assert
        elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    [Fact]
    public async Task Timed_WhenTaskFaults_ShouldPropagateItsException()
    {
        // Arrange
        Task failing = Task.FromException(new InvalidOperationException("boom"));

        // Act
        Func<Task> act = () => failing.Timed();

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }

    [Fact]
    public void Timed_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task task = null!;

        // Act
        Action act = () => task.Timed();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Fact]
    public async Task FirstSuccessful_WhenAnEarlierTaskFails_ShouldReturnTheFirstSuccess()
    {
        // Arrange
        TaskCompletionSource<int> failing = new TaskCompletionSource<int>();
        TaskCompletionSource<int> succeeding = new TaskCompletionSource<int>();
        TaskCompletionSource<int> late = new TaskCompletionSource<int>();
        Task<int> first = new[] { failing.Task, succeeding.Task, late.Task }.FirstSuccessful();

        // Act
        failing.SetException(new InvalidOperationException("mirror down"));
        bool completedAfterFailure = first.IsCompleted;
        succeeding.SetResult(2);
        int result = await first.WaitAsync(GenerousTimeout);
        late.SetResult(3);

        // Assert
        completedAfterFailure.Should().BeFalse();
        result.Should().Be(2);
    }

    [Fact]
    public async Task FirstSuccessful_WhenALaterTaskSucceedsFirst_ShouldReturnItWithoutWaitingForTheOthers()
    {
        // Arrange
        TaskCompletionSource<string> slow = new TaskCompletionSource<string>();
        TaskCompletionSource<string> fast = new TaskCompletionSource<string>();
        Task<string> first = new[] { slow.Task, fast.Task }.FirstSuccessful();

        // Act
        fast.SetResult("fast");
        string result = await first.WaitAsync(GenerousTimeout);

        // Assert
        result.Should().Be("fast");
        slow.Task.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task FirstSuccessful_WhenATaskIsCancelled_ShouldTreatItAsAFailure()
    {
        // Arrange
        TaskCompletionSource<int> cancelled = new TaskCompletionSource<int>();
        TaskCompletionSource<int> succeeding = new TaskCompletionSource<int>();
        Task<int> first = new[] { cancelled.Task, succeeding.Task }.FirstSuccessful();

        // Act
        cancelled.SetCanceled();
        succeeding.SetResult(5);
        int result = await first.WaitAsync(GenerousTimeout);

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public async Task FirstSuccessful_WhenEveryTaskFails_ShouldThrowAggregateExceptionWithEachFailure()
    {
        // Arrange
        InvalidOperationException firstFailure = new InvalidOperationException("first");
        TimeoutException secondFailure = new TimeoutException("second");
        TaskCompletionSource<int> first = new TaskCompletionSource<int>();
        TaskCompletionSource<int> second = new TaskCompletionSource<int>();
        TaskCompletionSource<int> third = new TaskCompletionSource<int>();
        Task<int> race = new[] { first.Task, second.Task, third.Task }.FirstSuccessful();

        // Act
        first.SetException(firstFailure);
        second.SetException(secondFailure);
        third.SetCanceled();
        Func<Task> act = () => race.WaitAsync(GenerousTimeout);

        // Assert
        AggregateException exception = (await act.Should().ThrowAsync<AggregateException>()).Which;
        exception.InnerExceptions.Should().HaveCount(3);
        exception.InnerExceptions.Should().Contain(firstFailure).And.Contain(secondFailure);
        exception.InnerExceptions.Should().ContainSingle(inner => inner is OperationCanceledException);
    }

    [Fact]
    public async Task FirstSuccessful_WhenATaskHasAlreadySucceeded_ShouldReturnItsResult()
    {
        // Arrange
        Task<int>[] tasks = { Task.FromException<int>(new InvalidOperationException()), Task.FromResult(9) };

        // Act
        int result = await tasks.FirstSuccessful();

        // Assert
        result.Should().Be(9);
    }

    [Fact]
    public void FirstSuccessful_WhenThereAreNoTasks_ShouldThrowArgumentException()
    {
        // Act
        Action act = () => Array.Empty<Task<int>>().FirstSuccessful();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("tasks");
    }

    [Fact]
    public void FirstSuccessful_WhenATaskIsNull_ShouldThrowArgumentException()
    {
        // Arrange
        Task<int>[] tasks = { Task.FromResult(1), null! };

        // Act
        Action act = () => tasks.FirstSuccessful();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("tasks");
    }

    [Fact]
    public void FirstSuccessful_WhenTasksAreNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Task<int>> tasks = null!;

        // Act
        Action act = () => tasks.FirstSuccessful();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("tasks");
    }

    [Fact]
    public async Task WithFallback_WhenTaskSucceeds_ShouldReturnItsResult()
    {
        // Act
        int result = await Task.FromResult(5).WithFallback(0);

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public async Task WithFallback_WhenTaskThrows_ShouldReturnTheFallback()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));

        // Act
        int result = await failing.WithFallback(-1);

        // Assert
        result.Should().Be(-1);
    }

    [Fact]
    public async Task WithFallback_WhenTaskIsCancelled_ShouldReturnTheFallback()
    {
        // Arrange
        Task<int> cancelled = Task.FromCanceled<int>(new CancellationToken(canceled: true));

        // Act
        int result = await cancelled.WithFallback(-1);

        // Assert
        result.Should().Be(-1);
    }

    [Fact]
    public async Task WithFallbackAndTimeout_WhenTaskCompletesInTime_ShouldReturnItsResult()
    {
        // Act
        int result = await DelayedValueAsync(5, TimeSpan.FromMilliseconds(10)).WithFallback(0, GenerousTimeout);

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public async Task WithFallbackAndTimeout_WhenTaskIsTooSlow_ShouldReturnTheFallback()
    {
        // Arrange
        TaskCompletionSource<int> never = new TaskCompletionSource<int>();

        // Act
        int result = await never.Task.WithFallback(-1, ShortTimeout);

        // Assert
        result.Should().Be(-1);
    }

    [Fact]
    public async Task WithFallbackAndTimeout_WhenTaskThrows_ShouldReturnTheFallback()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));

        // Act
        int result = await failing.WithFallback(-1, GenerousTimeout);

        // Assert
        result.Should().Be(-1);
    }

    [Fact]
    public async Task WithFallbackAndCallback_WhenTaskThrows_ShouldPassTheExceptionToTheCallback()
    {
        // Arrange
        InvalidOperationException failure = new InvalidOperationException("boom");
        Exception? received = null;

        // Act
        int result = await Task.FromException<int>(failure)
            .WithFallback(-1, Timeout.InfiniteTimeSpan, exception => received = exception);

        // Assert
        result.Should().Be(-1);
        received.Should().BeSameAs(failure);
    }

    [Fact]
    public async Task WithFallbackAndCallback_WhenTaskIsTooSlow_ShouldPassATimeoutExceptionToTheCallback()
    {
        // Arrange
        TaskCompletionSource<int> never = new TaskCompletionSource<int>();
        Exception? received = null;

        // Act
        int result = await never.Task.WithFallback(-1, ShortTimeout, exception => received = exception);

        // Assert
        result.Should().Be(-1);
        received.Should().BeOfType<TimeoutException>();
    }

    [Fact]
    public async Task WithFallbackAndCallback_WhenTaskSucceeds_ShouldNotCallTheCallback()
    {
        // Arrange
        Exception? received = null;

        // Act
        int result = await Task.FromResult(5).WithFallback(0, GenerousTimeout, exception => received = exception);

        // Assert
        result.Should().Be(5);
        received.Should().BeNull();
    }

    [Fact]
    public async Task WithFallbackAndCallback_WhenCallbackIsNull_ShouldStillReturnTheFallback()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));

        // Act
        int result = await failing.WithFallback(-1, Timeout.InfiniteTimeSpan, null);

        // Assert
        result.Should().Be(-1);
    }

    [Fact]
    public void WithFallback_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> task = null!;

        // Act
        Action act = () => task.WithFallback(0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Fact]
    public void WithFallbackAndTimeout_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> task = null!;

        // Act
        Action act = () => task.WithFallback(0, GenerousTimeout);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Fact]
    public void WithFallbackAndCallback_WhenTaskIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> task = null!;

        // Act
        Action act = () => task.WithFallback(0, GenerousTimeout, _ => { });

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("task");
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(-5_000)]
    public void WithFallbackAndTimeout_WhenTimeoutIsNegative_ShouldThrowArgumentOutOfRangeException(int milliseconds)
    {
        // Arrange
        Task<int> task = Task.FromResult(42);

        // Act
        Action act = () => task.WithFallback(-1, TimeSpan.FromMilliseconds(milliseconds));

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("timeout");
    }

    [Fact]
    public void WithFallbackAndTimeout_WhenTimeoutIsLongerThanSupported_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Task<int> task = Task.FromResult(42);

        // Act
        Action act = () => task.WithFallback(-1, TimeSpan.MaxValue);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("timeout");
    }

    [Fact]
    public void WithFallbackAndCallback_WhenTimeoutIsNegative_ShouldThrowWithoutCallingTheCallback()
    {
        // Arrange
        Exception? received = null;
        Task<int> task = Task.FromResult(42);

        // Act
        Action act = () => task.WithFallback(-1, TimeSpan.FromSeconds(-5), exception => received = exception);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("timeout");
        received.Should().BeNull();
    }

    [Fact]
    public async Task WithFallbackAndTimeout_WhenTimeoutIsZeroAndTaskHasCompleted_ShouldReturnItsResult()
    {
        // Arrange
        Task<int> task = Task.FromResult(42);

        // Act
        int result = await task.WithFallback(-1, TimeSpan.Zero);

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public async Task WhenAllSettled_WhenAnAsyncMethodObservesCancellation_ShouldReportAnOperationCanceledException()
    {
        // Arrange
        CancellationToken cancelled = new CancellationToken(canceled: true);
        Task<int>[] tasks = { ThrowIfCancelledAfterYieldAsync(cancelled) };

        // Act
        IReadOnlyList<TaskOutcome<int>> outcomes = await tasks.WhenAllSettled();

        // Assert
        tasks[0].IsCanceled.Should().BeTrue();
        outcomes[0].IsSuccess.Should().BeFalse();
        outcomes[0].Error.Should().BeOfType<OperationCanceledException>();
    }

    [Fact]
    public async Task WhenAllSettled_WhenTasksSucceedFailAndCancel_ShouldReportEachOutcomeInOrder()
    {
        // Arrange
        InvalidOperationException failure = new InvalidOperationException("boom");
        List<Task<int>> tasks = new List<Task<int>>
        {
            DelayedValueAsync(1, TimeSpan.FromMilliseconds(30)),
            Task.FromException<int>(failure),
            Task.FromCanceled<int>(new CancellationToken(canceled: true)),
            Task.FromResult(4),
        };

        // Act
        IReadOnlyList<TaskOutcome<int>> outcomes = await tasks.WhenAllSettled();

        // Assert
        outcomes.Should().HaveCount(4);
        outcomes[0].IsSuccess.Should().BeTrue();
        outcomes[0].Value.Should().Be(1);
        outcomes[0].Error.Should().BeNull();
        outcomes[1].IsSuccess.Should().BeFalse();
        outcomes[1].Value.Should().Be(0);
        outcomes[1].Error.Should().BeSameAs(failure);
        outcomes[2].IsSuccess.Should().BeFalse();
        outcomes[2].Error.Should().BeAssignableTo<OperationCanceledException>();
        outcomes[3].IsSuccess.Should().BeTrue();
        outcomes[3].Value.Should().Be(4);
    }

    [Fact]
    public async Task WhenAllSettled_WhenEveryTaskFails_ShouldNotThrow()
    {
        // Arrange
        Task<string>[] tasks =
        {
            Task.FromException<string>(new TimeoutException()),
            Task.FromException<string>(new ArgumentException("bad")),
        };

        // Act
        Func<Task<IReadOnlyList<TaskOutcome<string>>>> act = () => tasks.WhenAllSettled();

        // Assert
        IReadOnlyList<TaskOutcome<string>> outcomes = (await act.Should().NotThrowAsync()).Subject;
        outcomes[0].Error.Should().BeOfType<TimeoutException>();
        outcomes[1].Error.Should().BeOfType<ArgumentException>();
    }

    [Fact]
    public async Task WhenAllSettled_WhenATaskFailsLater_ShouldWaitForIt()
    {
        // Arrange
        TaskCompletionSource<int> pending = new TaskCompletionSource<int>();
        Task<IReadOnlyList<TaskOutcome<int>>> settling = new[] { Task.FromResult(1), pending.Task }.WhenAllSettled();
        bool completedEarly = settling.IsCompleted;

        // Act
        pending.SetException(new InvalidOperationException("late"));
        IReadOnlyList<TaskOutcome<int>> outcomes = await settling.WithTimeout(GenerousTimeout);

        // Assert
        completedEarly.Should().BeFalse();
        outcomes[1].Error.Should().BeOfType<InvalidOperationException>().Which.Message.Should().Be("late");
    }

    [Fact]
    public async Task WhenAllSettled_WhenSequenceIsEmpty_ShouldReturnAnEmptyList()
    {
        // Arrange
        IEnumerable<Task<int>> tasks = Enumerable.Empty<Task<int>>();

        // Act
        IReadOnlyList<TaskOutcome<int>> outcomes = await tasks.WhenAllSettled();

        // Assert
        outcomes.Should().BeEmpty();
    }

    [Fact]
    public void WhenAllSettled_WhenSequenceContainsNull_ShouldThrowArgumentException()
    {
        // Arrange
        Task<int>[] tasks = { Task.FromResult(1), null! };

        // Act
        Action act = () => tasks.WhenAllSettled();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("tasks");
    }

    [Fact]
    public void WhenAllSettled_WhenSequenceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Task<int>> tasks = null!;

        // Act
        Action act = () => tasks.WhenAllSettled();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("tasks");
    }

    private static async Task<int> DelayedValueAsync(int value, TimeSpan delay)
    {
        await Task.Delay(delay);
        return value;
    }

    private static async Task<int> ThrowIfCancelledAfterYieldAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        return 1;
    }
}
