using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtenstions
{
    /// <summary>
    /// Runs an async operation for every item with at most <paramref name="maxConcurrency"/> running at once,
    /// and returns the results in the original order. The usual way to call an API for 1,000 items without
    /// opening 1,000 connections.
    /// </summary>
    /// <example><c>string[] bodies = await urls.SelectAsync(FetchAsync, maxConcurrency: 4);</c></example>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="source">The items. Enumerated once, up front.</param>
    /// <param name="selector">The async operation.</param>
    /// <param name="maxConcurrency">How many operations may run at the same time. Must be at least 1.</param>
    /// <returns>The results, in the same order as <paramref name="source"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxConcurrency"/> is below 1.</exception>
    public static Task<TResult[]> SelectAsync<TSource, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, Task<TResult>> selector,
        int maxConcurrency)
    {
        Check.NotNull(selector);

        return source.SelectAsync((item, _) => selector(item), maxConcurrency, CancellationToken.None);
    }

    /// <summary>
    /// Runs an async operation for every item with at most <paramref name="maxConcurrency"/> running at once,
    /// and returns the results in the original order. After the first failure no new operations start,
    /// running ones receive a cancelled token, and the failure is rethrown.
    /// </summary>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="source">The items. Enumerated once, up front.</param>
    /// <param name="selector">The async operation; it receives a token that is cancelled on failure or cancellation.</param>
    /// <param name="maxConcurrency">How many operations may run at the same time. Must be at least 1.</param>
    /// <param name="cancellationToken">Stops starting new operations and is passed to running ones.</param>
    /// <returns>The results, in the same order as <paramref name="source"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxConcurrency"/> is below 1.</exception>
    public static Task<TResult[]> SelectAsync<TSource, TResult>(
        this IEnumerable<TSource> source,
        Func<TSource, CancellationToken, Task<TResult>> selector,
        int maxConcurrency,
        CancellationToken cancellationToken)
    {
        Check.NotNull(source);
        Check.NotNull(selector);
        Check.Positive(maxConcurrency);

        return SelectAsyncCore(source.ToList(), selector, maxConcurrency, cancellationToken);
    }

    private static async Task<TResult[]> SelectAsyncCore<TSource, TResult>(
        List<TSource> items,
        Func<TSource, CancellationToken, Task<TResult>> selector,
        int maxConcurrency,
        CancellationToken cancellationToken)
    {
        TResult[] results = new TResult[items.Count];
        using CancellationTokenSource stopSignal = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        int nextIndex = -1;

        // A fixed pool of workers pulls the next index, so at most maxConcurrency operations exist at a time.
        async Task RunWorkerAsync()
        {
            int index;
            while ((index = Interlocked.Increment(ref nextIndex)) < items.Count)
            {
                stopSignal.Token.ThrowIfCancellationRequested();
                try
                {
                    results[index] = await selector(items[index], stopSignal.Token).ConfigureAwait(false);
                }
                catch
                {
                    stopSignal.Cancel();
                    throw;
                }
            }
        }

        Task[] workers = Enumerable.Range(0, Math.Min(maxConcurrency, items.Count))
            .Select(_ => RunWorkerAsync())
            .ToArray();

        await Task.WhenAll(workers).ConfigureAwait(false);
        return results;
    }
}
