using System.Collections.Generic;
using System.Threading;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for <see cref="IDisposable"/> and for turning clean-up code into one.
/// </summary>
public static class DisposableExtensions
{
    /// <summary>
    /// Turns an action into an <see cref="IDisposable"/> that runs it exactly once, on the first
    /// <see cref="IDisposable.Dispose"/>; later disposes do nothing. Thread-safe.
    /// C# cannot call a method on a lambda, so assign it to a delegate first:
    /// <code>
    /// string previous = Console.Title;
    /// Action restore = () => Console.Title = previous;
    /// using (restore.AsDisposable())
    /// {
    ///     Console.Title = "Importing...";
    /// }
    /// </code>
    /// </summary>
    /// <param name="onDispose">The clean-up to run on dispose.</param>
    /// <returns>A disposable that runs <paramref name="onDispose"/> once.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onDispose"/> is <c>null</c>.</exception>
    public static IDisposable AsDisposable(this Action onDispose)
    {
        Check.NotNull(onDispose);

        return new ActionDisposable(onDispose);
    }

    /// <summary>
    /// Disposes every non-<c>null</c> item. A <see cref="IDisposable.Dispose"/> that throws does not stop the
    /// others from being disposed: when exactly one fails its exception is rethrown (with its stack trace)
    /// after the rest are disposed, and when several fail an <see cref="AggregateException"/> holds them all.
    /// </summary>
    /// <example><c>new IDisposable?[] { connection, transaction, reader }.DisposeAll();</c></example>
    /// <param name="disposables">The items to dispose; <c>null</c> items are skipped. Enumerated once.</param>
    /// <exception cref="ArgumentNullException"><paramref name="disposables"/> is <c>null</c>.</exception>
    /// <exception cref="AggregateException">More than one item failed to dispose.</exception>
    public static void DisposeAll(this IEnumerable<IDisposable?> disposables)
    {
        Check.NotNull(disposables);

        List<Exception> failures = new List<Exception>();
        foreach (IDisposable? disposable in disposables)
        {
            try
            {
                disposable?.Dispose();
            }
            catch (Exception exception)
            {
                // Collected, not swallowed: every failure is thrown below once the others are disposed.
                failures.Add(exception);
            }
        }

        if (failures.Count == 1)
        {
            failures[0].Rethrow();
        }

        if (failures.Count > 1)
        {
            throw new AggregateException("More than one item failed to dispose.", failures);
        }
    }

    private sealed class ActionDisposable : IDisposable
    {
        private Action? _onDispose;

        public ActionDisposable(Action onDispose)
        {
            _onDispose = onDispose;
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref _onDispose, null)?.Invoke();
        }
    }
}
