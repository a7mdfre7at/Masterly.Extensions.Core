using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for delegates and for chaining calls.
/// </summary>
/// <remarks>
/// C# cannot call a method directly on a lambda or a method name, so assign it to a delegate first:
/// <code>
/// Func&lt;string, Config&gt; load = LoadConfig;
/// Func&lt;string, Config&gt; cachedLoad = load.Memoize();
/// </code>
/// </remarks>
public static partial class FunctionExtensions
{
    /// <summary>
    /// Wraps the function so each argument is computed once and then served from a cache. Thread-safe:
    /// concurrent first calls for the same argument share one computation. A call that throws is not cached.
    /// Only memoize pure functions: same input, same output, no side effects.
    /// </summary>
    /// <typeparam name="T">The argument type. <c>null</c> is a valid argument.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="function">The function to cache.</param>
    /// <returns>The caching function. The cache lives as long as the returned delegate.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="function"/> is <c>null</c>.</exception>
    public static Func<T, TResult> Memoize<T, TResult>(this Func<T, TResult> function)
    {
        Check.NotNull(function);

        ConcurrentDictionary<NullSafeKey<T>, MemoCell<TResult>> cache = new ConcurrentDictionary<NullSafeKey<T>, MemoCell<TResult>>(
            new NullSafeKeyComparer<T>((IEqualityComparer<T>?)null));

        return argument => GetOrCompute(cache, new NullSafeKey<T>(argument), key => function(key.Value));
    }

    /// <summary>
    /// Wraps the two-argument function so each pair of arguments is computed once and then served from a cache.
    /// Thread-safe. Only memoize pure functions.
    /// </summary>
    /// <typeparam name="T1">The first argument type.</typeparam>
    /// <typeparam name="T2">The second argument type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="function">The function to cache.</param>
    /// <returns>The caching function. The cache lives as long as the returned delegate.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="function"/> is <c>null</c>.</exception>
    public static Func<T1, T2, TResult> Memoize<T1, T2, TResult>(this Func<T1, T2, TResult> function)
    {
        Check.NotNull(function);

        ConcurrentDictionary<(T1, T2), MemoCell<TResult>> cache = new ConcurrentDictionary<(T1, T2), MemoCell<TResult>>();

        return (first, second) => GetOrCompute(cache, (first, second), key => function(key.Item1, key.Item2));
    }

    // MemoCell makes concurrent first calls for the same key share one computation.
    // A failed computation is removed again, so the next call retries instead of replaying the exception.
    private static TResult GetOrCompute<TKey, TResult>(
        ConcurrentDictionary<TKey, MemoCell<TResult>> cache,
        TKey key,
        Func<TKey, TResult> compute)
        where TKey : notnull
    {
        MemoCell<TResult> entry = cache.GetOrAdd(
            key,
            newKey => new MemoCell<TResult>(() => compute(newKey)));

        try
        {
            return entry.Value;
        }
        catch
        {
            ((ICollection<KeyValuePair<TKey, MemoCell<TResult>>>)cache).Remove(
                new KeyValuePair<TKey, MemoCell<TResult>>(key, entry));
            throw;
        }
    }

    /// <summary>
    /// Wraps the action so it runs once, <paramref name="delay"/> after the last call in a burst of calls.
    /// Typical for search-as-you-type, auto-save and file watchers.
    /// The action runs on a thread-pool thread and should handle its own exceptions.
    /// </summary>
    /// <example>
    /// <code>
    /// Action save = SaveDraft;
    /// Action debouncedSave = save.Debounce(500.Milliseconds());   // call on every keystroke
    /// </code>
    /// </example>
    /// <param name="action">The action to run.</param>
    /// <param name="delay">The quiet period that must pass before the action runs.</param>
    /// <returns>The debounced action. Each call restarts the quiet period.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
    public static Action Debounce(this Action action, TimeSpan delay)
    {
        Check.NotNull(action);
        if (delay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(delay), delay, "The delay cannot be negative.");
        }

        object gate = new object();
        Timer? timer = null;

        return () =>
        {
            lock (gate)
            {
                timer ??= new Timer(_ => action(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                timer.Change(delay, Timeout.InfiniteTimeSpan);
            }
        };
    }

    /// <summary>
    /// Wraps the action so it runs at most once per <paramref name="interval"/>. The first call runs right away;
    /// calls during the interval are merged into one more run at its end, so the latest state is never missed.
    /// Typical for scroll and resize handlers, progress reporting and live refreshes.
    /// The trailing run happens on a thread-pool thread; the action should handle its own exceptions.
    /// </summary>
    /// <example>
    /// <code>
    /// Action refresh = RefreshDashboard;
    /// Action throttledRefresh = refresh.Throttle(1.Seconds());
    /// </code>
    /// </example>
    /// <param name="action">The action to run.</param>
    /// <param name="interval">The minimum time between runs.</param>
    /// <returns>The throttled action.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is negative.</exception>
    public static Action Throttle(this Action action, TimeSpan interval)
    {
        Check.NotNull(action);
        if (interval < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "The interval cannot be negative.");
        }

        return new Throttler(action, interval).Invoke;
    }

    /// <summary>
    /// Passes the value to a function, so calls read left to right instead of inside out:
    /// <c>input.Pipe(Parse).Pipe(Validate).Pipe(Score)</c> instead of <c>Score(Validate(Parse(input)))</c>.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="function">The function to apply.</param>
    /// <returns>The function's result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="function"/> is <c>null</c>.</exception>
    public static TResult Pipe<T, TResult>(this T value, Func<T, TResult> function)
    {
        Check.NotNull(function);

        return function(value);
    }

    /// <summary>
    /// Runs a side effect on the value and returns the value unchanged — for logging inside a chain:
    /// <c>order.Pipe(Price).Tap(p => logger.LogDebug("Priced {Total}", p.Total)).Pipe(Ship)</c>.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="action">The side effect.</param>
    /// <returns><paramref name="value"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <c>null</c>.</exception>
    public static T Tap<T>(this T value, Action<T> action)
    {
        Check.NotNull(action);

        action(value);
        return value;
    }
}
