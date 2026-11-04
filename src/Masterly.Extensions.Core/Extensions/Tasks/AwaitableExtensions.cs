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
}
