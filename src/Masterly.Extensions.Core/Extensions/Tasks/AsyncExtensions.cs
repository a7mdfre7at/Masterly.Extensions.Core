using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <summary>
/// Extension methods for <see cref="Task"/>.
/// </summary>
public static class AsyncExtensions
{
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
