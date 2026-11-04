using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <summary>
/// Makes everyday values awaitable. <c>await</c> works on anything with a <c>GetAwaiter()</c> method,
/// and an extension method counts, so these lines compile:
/// <code>
/// await 2.Seconds();                                // a delay
/// await cancellationToken;                          // until cancellation is requested
/// string[] pages = await urls.Select(FetchAsync);   // every task, results in order
/// </code>
/// </summary>
public static partial class AwaitableExtensions
{
    /// <summary>
    /// Awaits a delay: <c>await 500.Milliseconds();</c> is <c>await Task.Delay(500)</c>.
    /// </summary>
    /// <param name="delay">How long to wait.</param>
    /// <returns>An awaiter that completes after the delay.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative (other than infinite).</exception>
    public static TaskAwaiter GetAwaiter(this TimeSpan delay)
    {
        return Task.Delay(delay).GetAwaiter();
    }

    /// <summary>
    /// Awaits until cancellation is requested on the token. Completes normally (it does not throw),
    /// which makes it handy for "run until shutdown" loops: <c>await stoppingToken;</c>.
    /// A token that can never be cancelled (such as <see cref="CancellationToken.None"/>) never completes.
    /// </summary>
    /// <param name="cancellationToken">The token to wait on.</param>
    /// <returns>An awaiter that completes once cancellation is requested.</returns>
    public static TaskAwaiter GetAwaiter(this CancellationToken cancellationToken)
    {
        return WhenCancelled(cancellationToken).GetAwaiter();
    }

    /// <summary>
    /// Awaits every task in the sequence at once and returns their results in the same order.
    /// <c>string[] pages = await urls.Select(FetchAsync);</c> is <c>await Task.WhenAll(urls.Select(FetchAsync))</c>.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="tasks">The tasks. The sequence is enumerated once.</param>
    /// <returns>An awaiter for all results.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tasks"/> is <c>null</c>.</exception>
    public static TaskAwaiter<T[]> GetAwaiter<T>(this IEnumerable<Task<T>> tasks)
    {
        Check.NotNull(tasks);

        return Task.WhenAll(tasks).GetAwaiter();
    }

    /// <summary>
    /// Awaits every task in the sequence at once: <c>await files.Select(UploadAsync);</c>.
    /// </summary>
    /// <param name="tasks">The tasks. The sequence is enumerated once.</param>
    /// <returns>An awaiter that completes when all tasks complete.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tasks"/> is <c>null</c>.</exception>
    public static TaskAwaiter GetAwaiter(this IEnumerable<Task> tasks)
    {
        Check.NotNull(tasks);

        return Task.WhenAll(tasks).GetAwaiter();
    }

    /// <summary>
    /// Awaits a <see cref="WaitHandle"/> without blocking a thread: <c>await readyEvent;</c>. Works with handles that
    /// have no thread affinity, such as <see cref="ManualResetEvent"/>, <see cref="AutoResetEvent"/> and
    /// <see cref="Semaphore"/>. Waiting on an <see cref="AutoResetEvent"/> or a <see cref="Semaphore"/> consumes the
    /// signal or a count. Uses
    /// <see cref="ThreadPool.RegisterWaitForSingleObject(WaitHandle, WaitOrTimerCallback, object, int, bool)"/>,
    /// and the registration is always unregistered once the handle is signaled.
    /// A <see cref="Mutex"/> is rejected: it would be acquired by a thread-pool thread, so the awaiting code could
    /// never release it. For async mutual exclusion use <see cref="SemaphoreSlim"/>, for example
    /// <c>using (await semaphore.LockAsync()) { ... }</c>.
    /// </summary>
    /// <param name="handle">The handle to wait for.</param>
    /// <returns>An awaiter that completes when the handle is signaled.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="handle"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="handle"/> is a <see cref="Mutex"/>.</exception>
    public static TaskAwaiter GetAwaiter(this WaitHandle handle)
    {
        Check.NotNull(handle);
        if (handle is Mutex)
        {
            throw new ArgumentException(
                "A Mutex cannot be awaited: a thread-pool thread would own it and the caller could never release it. "
                + "Use SemaphoreSlim (for example 'using (await semaphore.LockAsync())') for async mutual exclusion.",
                nameof(handle));
        }

        TaskCompletionSource<bool> completion =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        RegisteredWaitHandle registration = ThreadPool.RegisterWaitForSingleObject(
            handle,
            static (state, _) => (state as TaskCompletionSource<bool>)?.TrySetResult(true),
            completion,
            Timeout.Infinite,
            executeOnlyOnce: true);

        // Attached after the registration exists, so it is unregistered even when the handle was already signaled
        // (the continuation then runs at once).
        _ = completion.Task.ContinueWith(
            static (_, state) => UnregisterWait(state as RegisteredWaitHandle),
            registration,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        return ((Task)completion.Task).GetAwaiter();
    }

    private static Task WhenCancelled(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        TaskCompletionSource<bool> completion =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        cancellationToken.Register(
            static state => (state as TaskCompletionSource<bool>)?.TrySetResult(true),
            completion);

        return completion.Task;
    }

    private static void UnregisterWait(RegisteredWaitHandle? registration)
    {
        registration?.Unregister(null);
    }
}
