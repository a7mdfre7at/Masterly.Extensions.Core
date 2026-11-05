using System;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class RetryTests
{
    private static readonly TimeSpan NoDelay = TimeSpan.Zero;
    private static readonly TimeSpan TinyDelay = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task ExecuteAsyncOfT_WhenFirstAttemptSucceeds_ShouldCallOperationOnce()
    {
        // Arrange
        int calls = 0;
        Func<Task<int>> operation = () =>
        {
            calls++;
            return Task.FromResult(42);
        };

        // Act
        int result = await Retry.ExecuteAsync(operation, maxAttempts: 3, NoDelay);

        // Assert
        result.ShouldBe(42);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenAttemptsFailThenSucceed_ShouldReturnTheSuccessfulResult()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: 2);

        // Act
        int result = await Retry.ExecuteAsync(flaky.RunAsync, maxAttempts: 3, TinyDelay);

        // Assert
        result.ShouldBe(3);
        flaky.Calls.ShouldBe(3);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenEveryAttemptFails_ShouldRethrowTheLastFailureAfterMaxAttempts()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: int.MaxValue);

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(flaky.RunAsync, maxAttempts: 4, NoDelay);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("attempt 4");
        flaky.Calls.ShouldBe(4);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenMaxAttemptsIsOne_ShouldNotRetry()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: 1);

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(flaky.RunAsync, maxAttempts: 1, NoDelay);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("attempt 1");
        flaky.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenShouldRetryReturnsFalse_ShouldStopImmediately()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: 2);

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(
            flaky.RunWithTokenAsync,
            maxAttempts: 5,
            NoDelay,
            shouldRetry: _ => false,
            CancellationToken.None);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("attempt 1");
        flaky.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenShouldRetryAcceptsOnlySomeExceptions_ShouldStopAtTheFirstRejectedOne()
    {
        // Arrange
        int calls = 0;
        Func<CancellationToken, Task<int>> operation = _ =>
        {
            calls++;
            Exception failure = calls == 1 ? new TimeoutException("slow") : new InvalidOperationException("broken");
            return Task.FromException<int>(failure);
        };

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(
            operation,
            maxAttempts: 5,
            NoDelay,
            shouldRetry: exception => exception is TimeoutException,
            CancellationToken.None);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("broken");
        calls.ShouldBe(2);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenShouldRetryIsNull_ShouldRetryEveryException()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: 2);

        // Act
        int result = await Retry.ExecuteAsync(
            flaky.RunWithTokenAsync,
            maxAttempts: 3,
            NoDelay,
            shouldRetry: null,
            CancellationToken.None);

        // Assert
        result.ShouldBe(3);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenCalled_ShouldPassTheTokenToTheOperation()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        CancellationToken received = default;
        Func<CancellationToken, Task<int>> operation = token =>
        {
            received = token;
            return Task.FromResult(1);
        };

        // Act
        await Retry.ExecuteAsync(operation, maxAttempts: 1, NoDelay, shouldRetry: null, cancellation.Token);

        // Assert
        received.ShouldBe(cancellation.Token);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenCancelledDuringBackoff_ShouldThrowOperationCanceledExceptionWithoutRetrying()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        TaskCompletionSource<bool> firstAttemptFailed = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        Func<CancellationToken, Task<int>> operation = _ =>
        {
            calls++;
            firstAttemptFailed.TrySetResult(true);
            return Task.FromException<int>(new InvalidOperationException("boom"));
        };
        Task<int> running = Retry.ExecuteAsync(
            operation,
            maxAttempts: 3,
            initialDelay: GenerousTimeout,
            shouldRetry: null,
            cancellation.Token);
        await firstAttemptFailed.Task.WithTimeout(GenerousTimeout);

        // Act
        cancellation.Cancel();
        Func<Task> act = () => running.WithTimeout(GenerousTimeout);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenCancelledInsideAnAttempt_ShouldNotRetry()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        int calls = 0;
        Func<CancellationToken, Task<int>> operation = _ =>
        {
            calls++;
            cancellation.Cancel();
            return Task.FromException<int>(new InvalidOperationException("boom"));
        };

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(
            operation,
            maxAttempts: 3,
            NoDelay,
            shouldRetry: null,
            cancellation.Token);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("boom");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsyncOfT_WhenTokenIsAlreadyCancelledAndOperationObservesIt_ShouldThrowWithoutRetrying()
    {
        // Arrange
        CancellationToken cancelled = new CancellationToken(canceled: true);
        int calls = 0;
        Func<CancellationToken, Task<int>> operation = token =>
        {
            calls++;
            token.ThrowIfCancellationRequested();
            return Task.FromResult(1);
        };

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(operation, maxAttempts: 3, NoDelay, shouldRetry: null, cancelled);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
        calls.ShouldBe(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ExecuteAsyncOfT_WhenMaxAttemptsIsBelowOne_ShouldThrowArgumentOutOfRangeException(int maxAttempts)
    {
        // Arrange
        Func<Task<int>> operation = () => Task.FromResult(1);

        // Act
        Action act = () => Retry.ExecuteAsync(operation, maxAttempts, NoDelay);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxAttempts");
    }

    [Fact]
    public void ExecuteAsyncOfT_WhenDelayIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Func<Task<int>> operation = () => Task.FromResult(1);

        // Act
        Action act = () => Retry.ExecuteAsync(operation, maxAttempts: 3, TimeSpan.FromMilliseconds(-1));

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("initialDelay");
    }

    [Fact]
    public void ExecuteAsyncOfT_WhenOperationIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<Task<int>> operation = null!;

        // Act
        Action act = () => Retry.ExecuteAsync(operation, maxAttempts: 3, NoDelay);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("operation");
    }

    [Fact]
    public void ExecuteAsyncOfT_WhenOperationWithTokenIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<CancellationToken, Task<int>> operation = null!;

        // Act
        Action act = () => Retry.ExecuteAsync(operation, 3, NoDelay, null, CancellationToken.None);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("operation");
    }

    [Fact]
    public void ExecuteAsyncOfT_WhenOperationWithTokenHasZeroMaxAttempts_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Func<CancellationToken, Task<int>> operation = _ => Task.FromResult(1);

        // Act
        Action act = () => Retry.ExecuteAsync(operation, 0, NoDelay, null, CancellationToken.None);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxAttempts");
    }

    [Fact]
    public async Task ExecuteAsync_WhenFirstAttemptSucceeds_ShouldCallOperationOnce()
    {
        // Arrange
        int calls = 0;
        Func<Task> operation = () =>
        {
            calls++;
            return Task.CompletedTask;
        };

        // Act
        await Retry.ExecuteAsync(operation, maxAttempts: 3, NoDelay);

        // Assert
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAttemptsFailThenSucceed_ShouldComplete()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: 2);
        Func<Task> operation = flaky.RunAsync;

        // Act
        await Retry.ExecuteAsync(operation, maxAttempts: 3, TinyDelay);

        // Assert
        flaky.Calls.ShouldBe(3);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEveryAttemptFails_ShouldRethrowTheLastFailureAfterMaxAttempts()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: int.MaxValue);
        Func<Task> operation = flaky.RunAsync;

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(operation, maxAttempts: 3, NoDelay);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("attempt 3");
        flaky.Calls.ShouldBe(3);
    }

    [Fact]
    public async Task ExecuteAsync_WhenShouldRetryReturnsFalse_ShouldStopImmediately()
    {
        // Arrange
        FlakyOperation flaky = new FlakyOperation(failuresBeforeSuccess: 2);
        Func<CancellationToken, Task> operation = flaky.RunWithTokenAsync;

        // Act
        Func<Task> act = () => Retry.ExecuteAsync(operation, 5, NoDelay, _ => false, CancellationToken.None);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldMatchWildcard("attempt 1");
        flaky.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCancelledDuringBackoff_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        TaskCompletionSource<bool> firstAttemptFailed = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Func<CancellationToken, Task> operation = _ =>
        {
            firstAttemptFailed.TrySetResult(true);
            return Task.FromException(new InvalidOperationException("boom"));
        };
        Task running = Retry.ExecuteAsync(operation, 3, GenerousTimeout, null, cancellation.Token);
        await firstAttemptFailed.Task.WithTimeout(GenerousTimeout);

        // Act
        cancellation.Cancel();
        Func<Task> act = () => running.WithTimeout(GenerousTimeout);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact]
    public void ExecuteAsync_WhenMaxAttemptsIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Func<Task> operation = () => Task.CompletedTask;

        // Act
        Action act = () => Retry.ExecuteAsync(operation, maxAttempts: 0, NoDelay);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxAttempts");
    }

    [Fact]
    public void ExecuteAsync_WhenDelayIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Func<CancellationToken, Task> operation = _ => Task.CompletedTask;

        // Act
        Action act = () => Retry.ExecuteAsync(operation, 3, TimeSpan.FromSeconds(-1), null, CancellationToken.None);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("initialDelay");
    }

    [Fact]
    public void ExecuteAsync_WhenOperationIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<Task> operation = null!;

        // Act
        Action act = () => Retry.ExecuteAsync(operation, maxAttempts: 3, NoDelay);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("operation");
    }

    [Fact]
    public void ExecuteAsync_WhenOperationWithTokenIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<CancellationToken, Task> operation = null!;

        // Act
        Action act = () => Retry.ExecuteAsync(operation, 3, NoDelay, null, CancellationToken.None);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("operation");
    }

    /// <summary>
    /// Fails with "attempt N" a fixed number of times, then returns the attempt number.
    /// </summary>
    private sealed class FlakyOperation
    {
        private readonly int _failuresBeforeSuccess;

        public FlakyOperation(int failuresBeforeSuccess)
        {
            _failuresBeforeSuccess = failuresBeforeSuccess;
        }

        public int Calls { get; private set; }

        public Task<int> RunAsync()
        {
            Calls++;
            return Calls <= _failuresBeforeSuccess
                ? Task.FromException<int>(new InvalidOperationException($"attempt {Calls}"))
                : Task.FromResult(Calls);
        }

        public Task<int> RunWithTokenAsync(CancellationToken cancellationToken)
        {
            return RunAsync();
        }
    }
}
