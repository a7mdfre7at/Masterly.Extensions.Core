using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <summary>
/// Retries a failing async operation with exponential backoff:
/// <code>
/// Order order = await Retry.ExecuteAsync(() => api.GetOrderAsync(id), maxAttempts: 3, initialDelay: 200.Milliseconds());
/// </code>
/// Waits <c>initialDelay</c> after the first failure, then twice as long after each next one (200 ms, 400 ms, 800 ms, ...).
/// The last failure is rethrown unchanged.
/// </summary>
/// <remarks>This is a static helper rather than an extension because C# cannot call a method on a lambda.</remarks>
public static class Retry
{
    private const int BackoffMultiplier = 2;
    private static readonly TimeSpan MaxDelay = TimeSpan.FromMilliseconds(int.MaxValue - 1);

    /// <summary>
    /// Runs <paramref name="operation"/> until it succeeds or <paramref name="maxAttempts"/> attempts have failed.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation to run.</param>
    /// <param name="maxAttempts">Total attempts, including the first. Must be at least 1.</param>
    /// <param name="initialDelay">The wait after the first failure; it doubles after each later failure.</param>
    /// <returns>The first successful result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts"/> is below 1 or <paramref name="initialDelay"/> is negative.</exception>
    public static Task<T> ExecuteAsync<T>(Func<Task<T>> operation, int maxAttempts, TimeSpan initialDelay)
    {
        Check.NotNull(operation);

        return ExecuteAsync(_ => operation(), maxAttempts, initialDelay, null, CancellationToken.None);
    }

    /// <summary>
    /// Runs <paramref name="operation"/> until it succeeds, a failure is not worth retrying,
    /// or <paramref name="maxAttempts"/> attempts have failed.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation to run; it receives <paramref name="cancellationToken"/>.</param>
    /// <param name="maxAttempts">Total attempts, including the first. Must be at least 1.</param>
    /// <param name="initialDelay">The wait after the first failure; it doubles after each later failure.</param>
    /// <param name="shouldRetry">Decides whether an exception is worth retrying; <c>null</c> retries every exception.</param>
    /// <param name="cancellationToken">Stops retrying and cancels the waits.</param>
    /// <returns>The first successful result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts"/> is below 1 or <paramref name="initialDelay"/> is negative.</exception>
    public static Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        int maxAttempts,
        TimeSpan initialDelay,
        Func<Exception, bool>? shouldRetry,
        CancellationToken cancellationToken)
    {
        Check.NotNull(operation);
        Check.Positive(maxAttempts);
        if (initialDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(initialDelay), initialDelay, "The delay cannot be negative.");
        }

        return ExecuteCoreAsync(operation, maxAttempts, initialDelay, shouldRetry, cancellationToken);
    }

    /// <summary>
    /// Runs <paramref name="operation"/> until it succeeds or <paramref name="maxAttempts"/> attempts have failed.
    /// </summary>
    /// <param name="operation">The operation to run.</param>
    /// <param name="maxAttempts">Total attempts, including the first. Must be at least 1.</param>
    /// <param name="initialDelay">The wait after the first failure; it doubles after each later failure.</param>
    /// <returns>A task that completes when an attempt succeeds.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts"/> is below 1 or <paramref name="initialDelay"/> is negative.</exception>
    public static Task ExecuteAsync(Func<Task> operation, int maxAttempts, TimeSpan initialDelay)
    {
        Check.NotNull(operation);

        return ExecuteAsync(_ => operation(), maxAttempts, initialDelay, null, CancellationToken.None);
    }

    /// <summary>
    /// Runs <paramref name="operation"/> until it succeeds, a failure is not worth retrying,
    /// or <paramref name="maxAttempts"/> attempts have failed.
    /// </summary>
    /// <param name="operation">The operation to run; it receives <paramref name="cancellationToken"/>.</param>
    /// <param name="maxAttempts">Total attempts, including the first. Must be at least 1.</param>
    /// <param name="initialDelay">The wait after the first failure; it doubles after each later failure.</param>
    /// <param name="shouldRetry">Decides whether an exception is worth retrying; <c>null</c> retries every exception.</param>
    /// <param name="cancellationToken">Stops retrying and cancels the waits.</param>
    /// <returns>A task that completes when an attempt succeeds.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts"/> is below 1 or <paramref name="initialDelay"/> is negative.</exception>
    public static Task ExecuteAsync(
        Func<CancellationToken, Task> operation,
        int maxAttempts,
        TimeSpan initialDelay,
        Func<Exception, bool>? shouldRetry,
        CancellationToken cancellationToken)
    {
        Check.NotNull(operation);

        return ExecuteAsync(
            async token =>
            {
                await operation(token).ConfigureAwait(false);
                return true;
            },
            maxAttempts,
            initialDelay,
            shouldRetry,
            cancellationToken);
    }

    private static async Task<T> ExecuteCoreAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        int maxAttempts,
        TimeSpan initialDelay,
        Func<Exception, bool>? shouldRetry,
        CancellationToken cancellationToken)
    {
        TimeSpan delay = initialDelay;

        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return await operation(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (CanRetry(exception, attempt, maxAttempts, shouldRetry, cancellationToken))
            {
                // Swallowed on purpose: another attempt follows. The final failure is not caught and propagates.
            }

            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            delay = delay.Ticks > MaxDelay.Ticks / BackoffMultiplier
                ? MaxDelay
                : TimeSpan.FromTicks(delay.Ticks * BackoffMultiplier);
        }
    }

    private static bool CanRetry(
        Exception exception,
        int attempt,
        int maxAttempts,
        Func<Exception, bool>? shouldRetry,
        CancellationToken cancellationToken)
    {
        return attempt < maxAttempts
            && !cancellationToken.IsCancellationRequested
            && (shouldRetry?.Invoke(exception) ?? true);
    }
}
