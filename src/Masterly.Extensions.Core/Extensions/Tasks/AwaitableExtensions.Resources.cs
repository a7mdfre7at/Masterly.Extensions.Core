using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <remarks>
/// A <see cref="SemaphoreSlim"/> is awaitable as a lock — <c>using (await _lock) { ... }</c> — and an
/// <see cref="IAsyncEnumerable{T}"/> is awaitable as a list: <c>List&lt;Order&gt; all = await GetOrdersAsync();</c>.
/// </remarks>
public static partial class AwaitableExtensions
{
    /// <summary>
    /// Awaits the semaphore as a lock: <c>using (await _lock) { ... }</c> is
    /// <c>using (await _lock.LockAsync()) { ... }</c>. The handle releases the semaphore when disposed, once,
    /// even if disposed twice.
    /// </summary>
    /// <example>
    /// <code>
    /// private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
    ///
    /// using (await _lock)
    /// {
    ///     // one caller at a time, and `await` is allowed inside
    /// }
    /// </code>
    /// </example>
    /// <param name="semaphore">The semaphore, usually <c>new SemaphoreSlim(1, 1)</c>.</param>
    /// <returns>An awaiter for the release handle.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="semaphore"/> is <c>null</c>.</exception>
    public static TaskAwaiter<IDisposable> GetAwaiter(this SemaphoreSlim semaphore)
    {
        Check.NotNull(semaphore);

        return semaphore.LockAsync().GetAwaiter();
    }

    /// <summary>
    /// Awaits an async stream as a list: <c>List&lt;Order&gt; all = await GetOrdersAsync();</c> reads every item.
    /// There is no cancellation here; to cancel, enumerate instead:
    /// <c>await foreach (Order order in GetOrdersAsync().WithCancellation(token))</c>.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The async stream. It is enumerated once, to the end.</param>
    /// <returns>An awaiter for the list of all items, in stream order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static TaskAwaiter<List<T>> GetAwaiter<T>(this IAsyncEnumerable<T> source)
    {
        Check.NotNull(source);

        return ToListCoreAsync(source).GetAwaiter();
    }

    private static async Task<List<T>> ToListCoreAsync<T>(IAsyncEnumerable<T> source)
    {
        List<T> items = new List<T>();
        await foreach (T item in source.ConfigureAwait(false))
        {
            items.Add(item);
        }

        return items;
    }
}
