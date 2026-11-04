using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <remarks>
/// A <see cref="TimeSpan"/> is also a periodic timer: <c>await foreach (long tick in 5.Seconds()) { ... }</c>
/// runs the body every five seconds until you <c>break</c>, and <c>5.Seconds().Every(stoppingToken)</c> does
/// the same but ends quietly when the token is cancelled. A <see cref="Lazy{T}"/> of a task is awaitable too:
/// <c>await lazyTask;</c> starts the task on the first await and every later await shares it.
/// </remarks>
public static partial class AwaitableExtensions
{
    private static readonly TimeSpan MaxInterval = TimeSpan.FromMilliseconds(int.MaxValue - 1);

    /// <summary>
    /// Awaits a lazily created task; the task is created (and so started) by the first await and shared by
    /// every later one — the classic "async lazy":
    /// <code>
    /// Lazy&lt;Task&lt;Config&gt;&gt; config = new Lazy&lt;Task&lt;Config&gt;&gt;(LoadConfigAsync);
    /// Config value = await config;
    /// </code>
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="lazyTask">The lazy task.</param>
    /// <returns>An awaiter for the task's result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lazyTask"/> is <c>null</c>.</exception>
    public static TaskAwaiter<T> GetAwaiter<T>(this Lazy<Task<T>> lazyTask)
    {
        Check.NotNull(lazyTask);

        return lazyTask.Value.GetAwaiter();
    }

    /// <summary>
    /// Awaits a lazily created task; the task is created (and so started) by the first await and shared by
    /// every later one: <c>await lazyWarmUp;</c>.
    /// </summary>
    /// <param name="lazyTask">The lazy task.</param>
    /// <returns>An awaiter that completes with the task.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lazyTask"/> is <c>null</c>.</exception>
    public static TaskAwaiter GetAwaiter(this Lazy<Task> lazyTask)
    {
        Check.NotNull(lazyTask);

        return lazyTask.Value.GetAwaiter();
    }

    /// <summary>
    /// Makes a <see cref="TimeSpan"/> a periodic timer for <c>await foreach</c>: each time the interval
    /// elapses the loop body runs with the tick number (1, 2, 3, ...), forever — <c>break</c> to stop.
    /// To stop on a <see cref="CancellationToken"/> instead, use <see cref="Every(TimeSpan, CancellationToken)"/>.
    /// </summary>
    /// <example><c>await foreach (long tick in 5.Seconds()) { await PollAsync(); }</c></example>
    /// <param name="interval">The time between ticks.</param>
    /// <returns>An enumerator that yields the tick number each time the interval elapses.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero, negative or longer than
    /// about 24 days.</exception>
    public static IAsyncEnumerator<long> GetAsyncEnumerator(this TimeSpan interval)
    {
        return interval.Every().GetAsyncEnumerator();
    }

    /// <summary>
    /// A periodic timer as a sequence: yields 1, 2, 3, ... each time the interval elapses, forever.
    /// </summary>
    /// <example><c>await foreach (long tick in 5.Seconds().Every()) { ... }</c></example>
    /// <param name="interval">The time between ticks.</param>
    /// <returns>The tick numbers, one per elapsed interval.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero, negative or longer than
    /// about 24 days.</exception>
    public static IAsyncEnumerable<long> Every(this TimeSpan interval)
    {
        return interval.Every(CancellationToken.None);
    }

    /// <summary>
    /// A periodic timer as a sequence: yields 1, 2, 3, ... each time the interval elapses, and ends quietly
    /// (without throwing) once <paramref name="cancellationToken"/> is cancelled — made for the main loop of a
    /// <c>BackgroundService</c>. On .NET 6+ the ticks do not drift; a slow loop body skips ticks rather than
    /// catching up.
    /// </summary>
    /// <example><c>await foreach (long tick in 30.Seconds().Every(stoppingToken)) { await SyncAsync(); }</c></example>
    /// <param name="interval">The time between ticks.</param>
    /// <param name="cancellationToken">Ends the sequence.</param>
    /// <returns>The tick numbers, one per elapsed interval, until cancellation.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero, negative or longer than
    /// about 24 days.</exception>
    public static IAsyncEnumerable<long> Every(this TimeSpan interval, CancellationToken cancellationToken)
    {
        if (interval <= TimeSpan.Zero || interval > MaxInterval)
        {
            throw new ArgumentOutOfRangeException(
                nameof(interval),
                interval,
                $"The interval must be positive and at most {MaxInterval}.");
        }

        return EveryCoreAsync(interval, cancellationToken);
    }

    private static async IAsyncEnumerable<long> EveryCoreAsync(
        TimeSpan interval,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
#if NET6_0_OR_GREATER
        using PeriodicTimer timer = new PeriodicTimer(interval);
#endif
        for (long tick = 1; ; tick++)
        {
#if NET6_0_OR_GREATER
            bool elapsed = await WaitForNextTickQuietlyAsync(timer, cancellationToken).ConfigureAwait(false);
#else
            bool elapsed = await DelayQuietlyAsync(interval, cancellationToken).ConfigureAwait(false);
#endif
            if (!elapsed)
            {
                yield break;
            }

            yield return tick;
        }
    }

#if NET6_0_OR_GREATER
    private static async Task<bool> WaitForNextTickQuietlyAsync(
        PeriodicTimer timer,
        CancellationToken cancellationToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // By design: cancellation ends the sequence instead of failing it.
            return false;
        }
    }
#else
    private static async Task<bool> DelayQuietlyAsync(TimeSpan interval, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // By design: cancellation ends the sequence instead of failing it.
            return false;
        }
    }
#endif
}
