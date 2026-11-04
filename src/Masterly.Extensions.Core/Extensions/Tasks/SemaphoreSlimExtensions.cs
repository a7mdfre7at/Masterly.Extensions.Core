using System.Threading.Tasks;
using Masterly.Extensions.Core.Internal;

namespace System.Threading;

/// <summary>
/// Turns <see cref="SemaphoreSlim"/> into an async-friendly lock you can release with <c>using</c>:
/// <code>
/// using (await _lock.LockAsync())
/// {
///     // only one caller at a time here, and `await` is allowed inside
/// }
/// </code>
/// </summary>
public static class SemaphoreSlimExtensions
{
    /// <summary>
    /// Waits for the semaphore and returns a handle that releases it when disposed.
    /// </summary>
    /// <param name="semaphore">The semaphore, usually <c>new SemaphoreSlim(1, 1)</c>.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A handle; dispose it (with <c>using</c>) to release. Disposing twice releases once.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="semaphore"/> is <c>null</c>.</exception>
    /// <exception cref="OperationCanceledException">The wait was cancelled.</exception>
    public static Task<IDisposable> LockAsync(this SemaphoreSlim semaphore, CancellationToken cancellationToken = default)
    {
        Check.NotNull(semaphore);

        return LockCoreAsync(semaphore, cancellationToken);
    }

    /// <summary>
    /// Blocks until the semaphore is free and returns a handle that releases it when disposed.
    /// Prefer <see cref="LockAsync"/> in async code.
    /// </summary>
    /// <param name="semaphore">The semaphore.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A handle; dispose it (with <c>using</c>) to release. Disposing twice releases once.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="semaphore"/> is <c>null</c>.</exception>
    /// <exception cref="OperationCanceledException">The wait was cancelled.</exception>
    public static IDisposable Lock(this SemaphoreSlim semaphore, CancellationToken cancellationToken = default)
    {
        Check.NotNull(semaphore);

        semaphore.Wait(cancellationToken);
        return new Releaser(semaphore);
    }

    private static async Task<IDisposable> LockCoreAsync(SemaphoreSlim semaphore, CancellationToken cancellationToken)
    {
        await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new Releaser(semaphore);
    }

    private sealed class Releaser : IDisposable
    {
        private SemaphoreSlim? _semaphore;

        public Releaser(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref _semaphore, null)?.Release();
        }
    }
}
