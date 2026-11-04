using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <summary>
/// Extension methods for <see cref="Task"/>.
/// </summary>
public static partial class AsyncExtensions
{
    // The longest wait Task.Delay accepts on every target framework.
    private static readonly TimeSpan MaxFallbackTimeout = TimeSpan.FromMilliseconds(int.MaxValue);

    /// <summary>
    /// Waits for the task, but fails with <see cref="TimeoutException"/> if it takes longer than <paramref name="timeout"/>.
    /// The task itself keeps running; only the wait is abandoned.
    /// </summary>
    /// <example><c>await client.SendAsync(request).WithTimeout(5.Seconds());</c></example>
    /// <param name="task">The task to wait for.</param>
    /// <param name="timeout">The maximum wait.</param>
    /// <returns>A task that completes like <paramref name="task"/>, or faults on timeout.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    /// <exception cref="TimeoutException">The timeout elapsed first.</exception>
    public static Task WithTimeout(this Task task, TimeSpan timeout)
    {
        return task.WithTimeout(timeout, CancellationToken.None);
    }

    /// <summary>
    /// Waits for the task, but fails with <see cref="TimeoutException"/> if it takes longer than <paramref name="timeout"/>.
    /// The task itself keeps running; only the wait is abandoned.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The task to wait for.</param>
    /// <param name="timeout">The maximum wait.</param>
    /// <returns>The task's result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    /// <exception cref="TimeoutException">The timeout elapsed first.</exception>
    public static Task<T> WithTimeout<T>(this Task<T> task, TimeSpan timeout)
    {
        return task.WithTimeout(timeout, CancellationToken.None);
    }

    /// <summary>
    /// Waits for the task, but fails with <see cref="TimeoutException"/> if it takes longer than <paramref name="timeout"/>.
    /// The task itself keeps running; only the wait is abandoned.
    /// </summary>
    /// <example><c>await client.SendAsync(request).WithTimeout(5.Seconds());</c></example>
    /// <param name="task">The task to wait for.</param>
    /// <param name="timeout">The maximum wait.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes like <paramref name="task"/>, or faults on timeout.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    /// <exception cref="TimeoutException">The timeout elapsed first.</exception>
    public static Task WithTimeout(this Task task, TimeSpan timeout, CancellationToken cancellationToken)
    {
        Check.NotNull(task);

#if NET6_0_OR_GREATER
        return task.WaitAsync(timeout, cancellationToken);
#else
        return WithTimeoutCoreAsync(task, timeout, cancellationToken);
#endif
    }

    /// <summary>
    /// Waits for the task, but fails with <see cref="TimeoutException"/> if it takes longer than <paramref name="timeout"/>.
    /// The task itself keeps running; only the wait is abandoned.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The task to wait for.</param>
    /// <param name="timeout">The maximum wait.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The task's result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    /// <exception cref="TimeoutException">The timeout elapsed first.</exception>
    public static Task<T> WithTimeout<T>(
        this Task<T> task,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        Check.NotNull(task);

#if NET6_0_OR_GREATER
        return task.WaitAsync(timeout, cancellationToken);
#else
        return WithTimeoutCoreAsync(task, timeout, cancellationToken);
#endif
    }

    /// <summary>
    /// Starts a task without awaiting it, and reports its failure to <paramref name="onError"/> instead of losing it.
    /// Use for background work whose result you do not need, such as sending telemetry.
    /// </summary>
    /// <example><c>SendWelcomeEmailAsync(user).Forget(ex => logger.LogError(ex, "Welcome e-mail failed"));</c></example>
    /// <param name="task">The task.</param>
    /// <param name="onError">Receives the exception if the task faults. Cancellation is not reported.</param>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="onError"/> is <c>null</c>.</exception>
    public static void Forget(this Task task, Action<Exception> onError)
    {
        Check.NotNull(task);
        Check.NotNull(onError);

        _ = task.ContinueWith(
            completedTask =>
            {
                if (completedTask.Exception is { } exception)
                {
                    onError(exception.GetBaseException());
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <summary>
    /// Awaits the task and also reports how long the wait took. Call it right where the task starts
    /// so the time covers the whole operation.
    /// </summary>
    /// <example><c>var (report, elapsed) = await BuildReportAsync().Timed();</c></example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <returns>The result and the time from this call until the task completed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    public static Task<(T Result, TimeSpan Elapsed)> Timed<T>(this Task<T> task)
    {
        Check.NotNull(task);

        return TimedCoreAsync(task, Stopwatch.StartNew());
    }

    /// <summary>
    /// Awaits the task and reports how long the wait took.
    /// </summary>
    /// <example><c>TimeSpan elapsed = await ImportAsync().Timed();</c></example>
    /// <param name="task">The task.</param>
    /// <returns>The time from this call until the task completed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    public static Task<TimeSpan> Timed(this Task task)
    {
        Check.NotNull(task);

        return TimedCoreAsync(task, Stopwatch.StartNew());
    }

    /// <summary>
    /// Returns the result of whichever task succeeds first — for hedged requests to several mirrors or replicas.
    /// Failed tasks are skipped; the others keep running (cancel them yourself if needed).
    /// </summary>
    /// <example><c>byte[] file = await mirrors.Select(DownloadAsync).FirstSuccessful();</c></example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="tasks">The competing tasks. Enumerated once.</param>
    /// <returns>The first successful result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tasks"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="tasks"/> is empty or contains <c>null</c>.</exception>
    /// <exception cref="AggregateException">Every task failed; it holds each failure.</exception>
    public static Task<T> FirstSuccessful<T>(this IEnumerable<Task<T>> tasks)
    {
        Check.NotNull(tasks);

        List<Task<T>> pending = tasks.ToList();
        if (pending.Count == 0 || pending.Any(task => task is null))
        {
            throw new ArgumentException("Provide at least one task, and no null tasks.", nameof(tasks));
        }

        return FirstSuccessfulCoreAsync(pending);
    }

    /// <summary>
    /// Returns <paramref name="fallback"/> instead of failing when the task throws.
    /// </summary>
    /// <example><c>decimal rate = await GetExchangeRateAsync().WithFallback(1.0m);</c></example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="fallback">The value to use when the task fails.</param>
    /// <returns>The task's result, or <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    public static Task<T> WithFallback<T>(this Task<T> task, T fallback)
    {
        return task.WithFallback(fallback, Timeout.InfiniteTimeSpan, null);
    }

    /// <summary>
    /// Returns <paramref name="fallback"/> instead of failing when the task throws or takes longer than
    /// <paramref name="timeout"/> — keep a page fast when a non-essential service is slow.
    /// </summary>
    /// <example><c>decimal price = await GetPriceAsync().WithFallback(0m, 2.Seconds());</c></example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="fallback">The value to use when the task fails or is too slow.</param>
    /// <param name="timeout">The maximum wait, or <see cref="Timeout.InfiniteTimeSpan"/>.</param>
    /// <returns>The task's result, or <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="timeout"/> is negative (other than <see cref="Timeout.InfiniteTimeSpan"/>) or longer than
    /// <see cref="int.MaxValue"/> milliseconds (about 24.8 days). Thrown at once, never turned into the fallback.
    /// </exception>
    public static Task<T> WithFallback<T>(this Task<T> task, T fallback, TimeSpan timeout)
    {
        return task.WithFallback(fallback, timeout, null);
    }

    /// <summary>
    /// Returns <paramref name="fallback"/> instead of failing when the task throws or takes longer than
    /// <paramref name="timeout"/>, and reports why to <paramref name="onFallback"/> — so failures are hidden
    /// from the user but not from your logs.
    /// </summary>
    /// <example><c>await GetPriceAsync().WithFallback(0m, 2.Seconds(), ex => logger.LogWarning(ex, "Price unavailable"));</c></example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="fallback">The value to use when the task fails or is too slow.</param>
    /// <param name="timeout">The maximum wait, or <see cref="Timeout.InfiniteTimeSpan"/>.</param>
    /// <param name="onFallback">Receives the failure (a <see cref="TimeoutException"/> on timeout); may be <c>null</c>.</param>
    /// <returns>The task's result, or <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="timeout"/> is negative (other than <see cref="Timeout.InfiniteTimeSpan"/>) or longer than
    /// <see cref="int.MaxValue"/> milliseconds (about 24.8 days). Thrown at once, never turned into the fallback.
    /// </exception>
    public static Task<T> WithFallback<T>(this Task<T> task, T fallback, TimeSpan timeout, Action<Exception>? onFallback)
    {
        Check.NotNull(task);
        if ((timeout < TimeSpan.Zero && timeout != Timeout.InfiniteTimeSpan) || timeout > MaxFallbackTimeout)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeout),
                timeout,
                "The timeout must be between zero and int.MaxValue milliseconds, or Timeout.InfiniteTimeSpan.");
        }

        return WithFallbackCoreAsync(task, fallback, timeout, onFallback);
    }

    /// <summary>
    /// Waits for every task and reports how each one ended, without throwing — like JavaScript's
    /// <c>Promise.allSettled</c>. Use it when some failures are acceptable, such as a batch of uploads.
    /// </summary>
    /// <example>
    /// <code>
    /// IReadOnlyList&lt;TaskOutcome&lt;string&gt;&gt; outcomes = await files.Select(UploadAsync).WhenAllSettled();
    /// int failed = outcomes.Count(o => !o.IsSuccess);
    /// </code>
    /// </example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="tasks">The tasks. Enumerated once.</param>
    /// <returns>One outcome per task, in the same order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tasks"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="tasks"/> contains <c>null</c>.</exception>
    public static Task<IReadOnlyList<TaskOutcome<T>>> WhenAllSettled<T>(this IEnumerable<Task<T>> tasks)
    {
        Check.NotNull(tasks);

        List<Task<T>> list = tasks.ToList();
        if (list.Any(task => task is null))
        {
            throw new ArgumentException("The sequence contains a null task.", nameof(tasks));
        }

        return WhenAllSettledCoreAsync(list);
    }

    private static async Task<IReadOnlyList<TaskOutcome<T>>> WhenAllSettledCoreAsync<T>(List<Task<T>> tasks)
    {
        List<TaskOutcome<T>> outcomes = new List<TaskOutcome<T>>(tasks.Count);
        foreach (Task<T> task in tasks)
        {
            try
            {
                outcomes.Add(TaskOutcome<T>.Success(await task.ConfigureAwait(false)));
            }
            catch (Exception exception)
            {
                // Reported, not swallowed: the exception is returned in the outcome.
                outcomes.Add(TaskOutcome<T>.Failure(exception));
            }
        }

        return outcomes;
    }

    private static async Task<T> FirstSuccessfulCoreAsync<T>(List<Task<T>> pending)
    {
        List<Exception> failures = new List<Exception>();

        while (pending.Count > 0)
        {
            Task<T> finished = await Task.WhenAny(pending).ConfigureAwait(false);
            pending.Remove(finished);

            if (finished.Status == TaskStatus.RanToCompletion)
            {
                return await finished.ConfigureAwait(false);
            }

            failures.Add(finished.Exception?.GetBaseException() ?? new TaskCanceledException(finished));
        }

        throw new AggregateException("Every task failed.", failures);
    }

    private static async Task<T> WithFallbackCoreAsync<T>(
        Task<T> task,
        T fallback,
        TimeSpan timeout,
        Action<Exception>? onFallback)
    {
        try
        {
            return await task.WithTimeout(timeout).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            // Not silent: the failure goes to onFallback, which callers use for logging.
            onFallback?.Invoke(exception);
            return fallback;
        }
    }

    private static async Task<(T Result, TimeSpan Elapsed)> TimedCoreAsync<T>(Task<T> task, Stopwatch stopwatch)
    {
        T result = await task.ConfigureAwait(false);
        return (result, stopwatch.Elapsed);
    }

    private static async Task<TimeSpan> TimedCoreAsync(Task task, Stopwatch stopwatch)
    {
        await task.ConfigureAwait(false);
        return stopwatch.Elapsed;
    }

#if !NET6_0_OR_GREATER
    private static async Task WithTimeoutCoreAsync(Task task, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using CancellationTokenSource delayCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        Task delay = Task.Delay(timeout, delayCancellation.Token);
        Task finished = await Task.WhenAny(task, delay).ConfigureAwait(false);

        if (finished != task)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new TimeoutException($"The operation did not complete within {timeout}.");
        }

        delayCancellation.Cancel();
        await task.ConfigureAwait(false);
    }

    private static async Task<T> WithTimeoutCoreAsync<T>(
        Task<T> task,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        await WithTimeoutCoreAsync((Task)task, timeout, cancellationToken).ConfigureAwait(false);
        return await task.ConfigureAwait(false);
    }
#endif
}
