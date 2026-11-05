using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class AsyncChainingTests
{
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ShortDelay = TimeSpan.FromMilliseconds(20);

    [Fact]
    public async Task Then_WhenTaskSucceeds_ShouldMapTheResult()
    {
        // Arrange
        Task<int> task = Task.FromResult(21);

        // Act
        int result = await task.Then(value => value * 2);

        // Assert
        result.ShouldBe(42);
    }

    [Fact]
    public async Task Then_WhenNextReturnsATypedTask_ShouldFlattenTheResult()
    {
        // Arrange
        Task<int> task = Task.FromResult(21);

        // Act
        Task<int> chained = task.Then(value => Task.FromResult(value * 2));
        int result = await chained;

        // Assert
        result.ShouldBe(42);
    }

    [Fact]
    public async Task Then_WhenNextReturnsAPlainTask_ShouldWaitForIt()
    {
        // Arrange
        Task<int> task = Task.FromResult(7);
        int seen = 0;

        // A typed delegate, so the call binds to Then(Func<T, Task>) and not to Then(Func<T, Task<TResult>>).
        Func<int, Task> next = async value =>
        {
            await Task.Delay(ShortDelay);
            seen = value;
        };

        // Act
        Task chained = task.Then(next);
        await chained.WithTimeout(GenerousTimeout);

        // Assert
        seen.ShouldBe(7);
    }

    [Fact]
    public async Task Then_WhenNextIsAnAction_ShouldRunItWithTheResult()
    {
        // Arrange
        Task<string> task = Task.FromResult("done");
        string? seen = null;

        // Act
        await task.Then(value => { seen = value; });

        // Assert
        seen.ShouldBe("done");
    }

    [Fact]
    public async Task Then_WhenPlainTaskSucceeds_ShouldProduceTheValue()
    {
        // Arrange
        Task task = Task.CompletedTask;

        // Act
        int result = await task.Then(() => 5);

        // Assert
        result.ShouldBe(5);
    }

    [Fact]
    public async Task Then_WhenPlainTaskSucceedsAndNextReturnsATypedTask_ShouldFlattenTheResult()
    {
        // Arrange
        Task task = Task.CompletedTask;

        // Act
        Task<int> chained = task.Then(() => Task.FromResult(5));
        int result = await chained;

        // Assert
        result.ShouldBe(5);
    }

    [Fact]
    public async Task Then_WhenPlainTaskSucceedsAndNextReturnsAPlainTask_ShouldWaitForIt()
    {
        // Arrange
        Task task = Task.CompletedTask;
        bool ran = false;

        // A typed delegate, so the call binds to Then(Func<Task>) and not to Then(Func<Task<TResult>>).
        Func<Task> next = async () =>
        {
            await Task.Delay(ShortDelay);
            ran = true;
        };

        // Act
        Task chained = task.Then(next);
        await chained.WithTimeout(GenerousTimeout);

        // Assert
        ran.ShouldBeTrue();
    }

    [Fact]
    public async Task Then_WhenPlainTaskSucceedsAndNextIsAnAction_ShouldRunIt()
    {
        // Arrange
        Task task = Task.CompletedTask;
        bool ran = false;

        // Act
        await task.Then(() => { ran = true; });

        // Assert
        ran.ShouldBeTrue();
    }

    [Fact]
    public async Task Then_WhenTaskFaults_ShouldPropagateTheOriginalExceptionAndSkipNext()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));
        bool nextRan = false;

        // Act
        Func<Task> act = () => failing.Then(value =>
        {
            nextRan = true;
            return value;
        });

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
        nextRan.ShouldBeFalse();
    }

    [Fact]
    public async Task Then_WhenTaskIsCancelled_ShouldPropagateCancellationAndSkipNext()
    {
        // Arrange
        Task<int> cancelled = Task.FromCanceled<int>(new CancellationToken(canceled: true));
        bool nextRan = false;

        // Act
        Func<Task> act = () => cancelled.Then(_ => nextRan = true);

        // Assert
        await Should.ThrowAsync<TaskCanceledException>(act);
        nextRan.ShouldBeFalse();
    }

    [Fact]
    public async Task Then_WhenNextThrows_ShouldFaultWithThatException()
    {
        // Arrange
        Task<int> task = Task.FromResult(1);
        Func<int, int> failing = _ => throw new FormatException("bad");

        // Act
        Func<Task> act = () => task.Then(failing);

        // Assert
        (await Should.ThrowAsync<FormatException>(act)).Message.ShouldMatchWildcard("bad");
    }

    [Fact]
    public void Then_WhenTaskIsNull_ShouldThrowArgumentNullExceptionAtCallTime()
    {
        // Arrange
        Task<int> task = null!;

        // Act
        Action act = () => task.Then(value => value);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("task");
    }

    [Fact]
    public void Then_WhenNextIsNull_ShouldThrowArgumentNullExceptionAtCallTime()
    {
        // Arrange
        Task task = Task.CompletedTask;
        Action next = null!;

        // Act
        Action act = () => task.Then(next);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("next");
    }

    [Fact]
    public async Task Catch_WhenTaskFaultsWithTheExceptionType_ShouldReturnTheHandlerValue()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new TimeoutException());

        // Act
        int result = await failing.Catch<TimeoutException, int>(_ => -1);

        // Assert
        result.ShouldBe(-1);
    }

    [Fact]
    public async Task Catch_WhenExceptionDerivesFromTheExceptionType_ShouldHandleIt()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new ArgumentNullException("value"));

        // Act
        string result = await failing
            .Then(value => value.ToString())
            .Catch<ArgumentException, string>(exception => exception.ParamName ?? "");

        // Assert
        result.ShouldBe("value");
    }

    [Fact]
    public async Task Catch_WhenExceptionDoesNotMatch_ShouldPropagateItAndSkipTheHandler()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));
        bool handlerRan = false;

        // Act
        Func<Task> act = () => failing.Catch<TimeoutException, int>(_ =>
        {
            handlerRan = true;
            return 0;
        });

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
        handlerRan.ShouldBeFalse();
    }

    [Fact]
    public async Task Catch_WhenTaskSucceeds_ShouldReturnItsResultWithoutCallingTheHandler()
    {
        // Arrange
        Task<int> task = Task.FromResult(3);
        bool handlerRan = false;

        // Act
        int result = await task.Catch<Exception, int>(_ =>
        {
            handlerRan = true;
            return 0;
        });

        // Assert
        result.ShouldBe(3);
        handlerRan.ShouldBeFalse();
    }

    [Fact]
    public async Task Catch_WhenTaskIsCancelledAndTypeIsUnrelated_ShouldPropagateCancellation()
    {
        // Arrange
        Task<int> cancelled = Task.FromCanceled<int>(new CancellationToken(canceled: true));

        // Act
        Func<Task> act = () => cancelled.Catch<TimeoutException, int>(_ => -1);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact]
    public async Task Catch_WhenTaskIsCancelledAndTypeIsOperationCanceled_ShouldHandleIt()
    {
        // Arrange
        Task<int> cancelled = Task.FromCanceled<int>(new CancellationToken(canceled: true));

        // Act
        int result = await cancelled.Catch<OperationCanceledException, int>(_ => -1);

        // Assert
        result.ShouldBe(-1);
    }

    [Fact]
    public async Task Catch_WhenPlainTaskFaultsWithTheExceptionType_ShouldRunTheHandlerAndComplete()
    {
        // Arrange
        Task failing = Task.FromException(new TimeoutException("slow"));
        Exception? seen = null;

        // Act
        await failing.Catch<TimeoutException>(exception => seen = exception);

        // Assert
        seen.ShouldBeOfType<TimeoutException>().Message.ShouldBe("slow");
    }

    [Fact]
    public async Task Catch_WhenPlainTaskFaultsWithAnotherType_ShouldPropagateIt()
    {
        // Arrange
        Task failing = Task.FromException(new InvalidOperationException("boom"));

        // Act
        Func<Task> act = () => failing.Catch<TimeoutException>(_ => { });

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
    }

    [Fact]
    public async Task Catch_WhenPlainTaskSucceeds_ShouldCompleteWithoutCallingTheHandler()
    {
        // Arrange
        Task task = Task.Delay(ShortDelay);
        bool handlerRan = false;

        // Act
        await task.Catch<Exception>(_ => handlerRan = true).WithTimeout(GenerousTimeout);

        // Assert
        handlerRan.ShouldBeFalse();
    }

    [Fact]
    public async Task Then_WhenTypedTaskFaultsBeforeAPlainTaskStep_ShouldPropagateAndSkipNext()
    {
        // Arrange
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));
        bool nextRan = false;
        Func<int, Task> next = _ =>
        {
            nextRan = true;
            return Task.CompletedTask;
        };

        // Act
        Func<Task> act = () => failing.Then(next);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
        nextRan.ShouldBeFalse();
    }

    [Fact]
    public async Task Then_WhenPlainTaskStepFaults_ShouldFaultWithThatException()
    {
        // Arrange
        Task task = Task.CompletedTask;
        Func<Task> next = () => Task.FromException(new FormatException("bad"));

        // Act
        Func<Task> act = () => task.Then(next);

        // Assert
        (await Should.ThrowAsync<FormatException>(act)).Message.ShouldMatchWildcard("bad");
    }

    [Fact]
    public void Then_WhenTypedTaskIsNullAndNextReturnsAPlainTask_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> task = null!;
        Func<int, Task> next = _ => Task.CompletedTask;

        // Act
        Action act = () => task.Then(next);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("task");
    }

    [Fact]
    public void Then_WhenPlainTaskStepIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task<int> typedTask = Task.FromResult(1);
        Task plainTask = Task.CompletedTask;
        Func<int, Task> typedNext = null!;
        Func<Task> plainNext = null!;

        // Act
        Action typedAct = () => typedTask.Then(typedNext);
        Action plainAct = () => plainTask.Then(plainNext);

        // Assert
        Should.Throw<ArgumentNullException>(typedAct).ParamName.ShouldBe("next");
        Should.Throw<ArgumentNullException>(plainAct).ParamName.ShouldBe("next");
    }

    [Fact]
    public void Then_WhenPlainTaskIsNullAndNextReturnsAPlainTask_ShouldThrowArgumentNullException()
    {
        // Arrange
        Task task = null!;
        Func<Task> next = () => Task.CompletedTask;

        // Act
        Action act = () => task.Then(next);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("task");
    }

    [Fact]
    public async Task ThenAndCatch_WhenChained_ShouldReadLikeAPromise()
    {
        // Arrange
        Task<string> good = Task.FromResult("4");
        Task<string> bad = Task.FromResult("x");

        // Act
        int parsed = await good.Then(ParseInt).Catch<FormatException, int>(_ => 0);
        int fallback = await bad.Then(ParseInt).Catch<FormatException, int>(_ => 0);

        // Assert
        parsed.ShouldBe(4);
        fallback.ShouldBe(0);
    }

    [Fact]
    public void Catch_WhenTaskIsNull_ShouldThrowArgumentNullExceptionAtCallTime()
    {
        // Arrange
        Task<int> task = null!;

        // Act
        Action act = () => task.Catch<Exception, int>(_ => 0);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("task");
    }

    [Fact]
    public void Catch_WhenHandlerIsNull_ShouldThrowArgumentNullExceptionAtCallTime()
    {
        // Arrange
        Task task = Task.CompletedTask;

        // Act
        Action act = () => task.Catch<Exception>(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    [Fact]
    public async Task InCompletionOrder_WhenTasksCompleteOutOfOrder_ShouldYieldThemInCompletionOrder()
    {
        // Arrange
        // Plain sources complete their continuations inline, so the completion order below is deterministic.
        TaskCompletionSource<string>[] sources = Enumerable.Range(0, 3)
            .Select(_ => new TaskCompletionSource<string>())
            .ToArray();
        Task<string>[] ordered = sources.Select(source => source.Task).InCompletionOrder().ToArray();

        // Act
        sources[2].SetResult("c");
        sources[0].SetResult("a");
        sources[1].SetResult("b");
        string[] results = await Task.WhenAll(ordered).WithTimeout(GenerousTimeout);

        // Assert
        results.ShouldBe(new[] { "c", "a", "b" });
    }

    [Fact]
    public async Task InCompletionOrder_WhenATaskFaults_ShouldPropagateItsExceptionUnwrapped()
    {
        // Arrange
        TaskCompletionSource<int> slow = new TaskCompletionSource<int>();
        Task<int> failing = Task.FromException<int>(new InvalidOperationException("boom"));

        // Act
        Task<int>[] ordered = new[] { slow.Task, failing }.InCompletionOrder().ToArray();
        Func<Task> act = () => ordered[0].WithTimeout(GenerousTimeout);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
        ordered[1].IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task InCompletionOrder_WhenATaskIsCancelled_ShouldPropagateCancellation()
    {
        // Arrange
        Task<int> cancelled = Task.FromCanceled<int>(new CancellationToken(canceled: true));

        // Act
        Task<int> first = new[] { cancelled }.InCompletionOrder().Single();
        Func<Task> act = () => first.WithTimeout(GenerousTimeout);

        // Assert
        await Should.ThrowAsync<TaskCanceledException>(act);
        first.IsCanceled.ShouldBeTrue();
    }

    [Fact]
    public void InCompletionOrder_WhenSequenceIsEmpty_ShouldReturnEmpty()
    {
        // Act
        IEnumerable<Task<int>> ordered = Enumerable.Empty<Task<int>>().InCompletionOrder();

        // Assert
        ordered.ShouldBeEmpty();
    }

    [Fact]
    public void InCompletionOrder_WhenCalled_ShouldEnumerateTheInputOnce()
    {
        // Arrange
        int enumerations = 0;
        IEnumerable<Task<int>> tasks = Enumerable.Range(0, 3).Select(number =>
        {
            enumerations++;
            return Task.FromResult(number);
        });

        // Act
        IEnumerable<Task<int>> ordered = tasks.InCompletionOrder();
        int count = ordered.Count() + ordered.Count();

        // Assert
        count.ShouldBe(6);
        enumerations.ShouldBe(3);
    }

    [Fact]
    public void InCompletionOrder_WhenSequenceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Task<int>> tasks = null!;

        // Act
        Action act = () => tasks.InCompletionOrder();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("tasks");
    }

    [Fact]
    public void InCompletionOrder_WhenSequenceContainsNull_ShouldThrowArgumentException()
    {
        // Arrange
        Task<int>[] tasks = { Task.FromResult(1), null! };

        // Act
        Action act = () => tasks.InCompletionOrder();

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("tasks");
    }

    private static int ParseInt(string text)
    {
        return int.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
    }
}
