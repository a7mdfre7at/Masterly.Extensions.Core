using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class FunctionExtensions
{
    /// <summary>
    /// Wraps an async operation so that concurrent calls share one run: while a call is in flight, every
    /// other call returns the <b>same</b> task; once it completes (with a result or an exception) the next call
    /// starts a fresh run. Nothing is cached after completion. This is Go's <c>singleflight</c>, the fix for the
    /// "thundering herd" on a cache miss: a hundred requests arriving while the value is being loaded trigger one
    /// load, not a hundred.
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="Memoize{T, TResult}"/>, which keeps every result forever, <c>SingleFlight</c> only
    /// de-duplicates calls that overlap in time. Memoize an operation whose answer never changes; single-flight
    /// one whose answer should be refreshed on every call that is not already being served.
    /// </remarks>
    /// <example>
    /// <code>
    /// Func&lt;Task&lt;Config&gt;&gt; load = LoadConfigFromDatabaseAsync;
    /// Func&lt;Task&lt;Config&gt;&gt; loadOnce = load.SingleFlight();
    ///
    /// // 100 concurrent callers, one database round trip:
    /// Config[] configs = await Enumerable.Range(0, 100).Select(_ =&gt; loadOnce());
    /// </code>
    /// </example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation to de-duplicate. It is never run while a lock is held.</param>
    /// <returns>A function that returns the in-flight task, or starts a new run when none is in flight.
    /// The returned task completes with the operation's result, or faults with its exception.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    public static Func<Task<T>> SingleFlight<T>(this Func<Task<T>> operation)
    {
        Check.NotNull(operation);

        object gate = new object();
        Task<T>? inFlight = null;

        return () =>
        {
            TaskCompletionSource<T> completion;
            lock (gate)
            {
                if (inFlight is { } running)
                {
                    return running;
                }

                completion = CreateCompletion<T>();
                inFlight = completion.Task;
            }

            Task<T> flight = completion.Task;
            _ = RunFlightAsync(
                operation,
                completion,
                () =>
                {
                    lock (gate)
                    {
                        if (ReferenceEquals(inFlight, flight))
                        {
                            inFlight = null;
                        }
                    }
                });

            return flight;
        };
    }

    /// <summary>
    /// Wraps a keyed async operation so that concurrent calls <b>for the same key</b> share one run: while a call
    /// for a key is in flight, every other call for that key returns the same task; different keys run
    /// independently. Once a run completes (with a result or an exception) the next call for its key starts a
    /// fresh run. Nothing is cached after completion.
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="Memoize{T, TResult}"/>, which keeps every result forever, <c>SingleFlight</c> only
    /// de-duplicates calls that overlap in time — the classic fix for a cache stampede: when an entry expires,
    /// all the requests that miss at once trigger one reload per key instead of one per request.
    /// </remarks>
    /// <example>
    /// <code>
    /// Func&lt;int, Task&lt;User&gt;&gt; fetch = FetchUserAsync;
    /// Func&lt;int, Task&lt;User&gt;&gt; fetchOnce = fetch.SingleFlight();
    ///
    /// Task&lt;User&gt; first = fetchOnce(42);
    /// Task&lt;User&gt; second = fetchOnce(42);   // same task as `first` while it is running
    /// </code>
    /// </example>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation to de-duplicate per key. It is never run while a lock is held.</param>
    /// <returns>A function that returns the in-flight task for the key, or starts a new run when none is in
    /// flight for it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    public static Func<TKey, Task<T>> SingleFlight<TKey, T>(this Func<TKey, Task<T>> operation)
        where TKey : notnull
    {
        Check.NotNull(operation);

        ConcurrentDictionary<TKey, Task<T>> inFlight = new ConcurrentDictionary<TKey, Task<T>>();

        return key =>
        {
            if (inFlight.TryGetValue(key, out Task<T>? running))
            {
                return running;
            }

            TaskCompletionSource<T> completion = CreateCompletion<T>();
            Task<T> flight = completion.Task;
            Task<T> winner = inFlight.GetOrAdd(key, flight);
            if (!ReferenceEquals(winner, flight))
            {
                return winner;
            }

            // Removing the pair (not just the key) guarantees that only this finished run is removed,
            // never a newer run that a later call has already registered under the same key.
            KeyValuePair<TKey, Task<T>> entry = new KeyValuePair<TKey, Task<T>>(key, flight);
            _ = RunFlightAsync(
                () => operation(key),
                completion,
                () => ((ICollection<KeyValuePair<TKey, Task<T>>>)inFlight).Remove(entry));

            return flight;
        };
    }

    /// <summary>
    /// Wraps an async operation with "only the latest call matters" semantics, made for search-as-you-type:
    /// every call cancels the token handed to the previous call that is still running, so a stale response can
    /// never overtake a newer one. The token given to the operation is linked with the caller's own token, so
    /// either cancels it.
    /// </summary>
    /// <remarks>
    /// A superseded call observes whatever its operation does with cancellation — usually it throws
    /// <see cref="OperationCanceledException"/>, which the superseded caller should expect and ignore.
    /// The linked token source of each call is disposed once that call completes.
    /// </remarks>
    /// <example>
    /// <code>
    /// Func&lt;string, CancellationToken, Task&lt;Product[]&gt;&gt; search = SearchAsync;
    /// Func&lt;string, CancellationToken, Task&lt;Product[]&gt;&gt; searchLatest = search.Latest();
    ///
    /// // on every keystroke; an older search still running is cancelled
    /// Product[] results = await searchLatest(query, cancellationToken);
    /// </code>
    /// </example>
    /// <typeparam name="TArg">The argument type.</typeparam>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation. It must honour the token it is given.</param>
    /// <returns>A function that runs the operation and cancels the previous in-flight call.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    public static Func<TArg, CancellationToken, Task<T>> Latest<TArg, T>(
        this Func<TArg, CancellationToken, Task<T>> operation)
    {
        Check.NotNull(operation);

        LatestSwitch latest = new LatestSwitch();

        return (argument, cancellationToken) =>
            latest.Run(token => operation(argument, token), cancellationToken);
    }

    /// <summary>
    /// Wraps an async operation with "only the latest call matters" semantics: every call cancels the token
    /// handed to the previous call that is still running. The token given to the operation is linked with the
    /// caller's own token, so either cancels it.
    /// </summary>
    /// <remarks>
    /// A superseded call observes whatever its operation does with cancellation — usually it throws
    /// <see cref="OperationCanceledException"/>. The linked token source of each call is disposed once that
    /// call completes.
    /// </remarks>
    /// <example>
    /// <code>
    /// Func&lt;CancellationToken, Task&lt;Report&gt;&gt; build = BuildReportAsync;
    /// Func&lt;CancellationToken, Task&lt;Report&gt;&gt; buildLatest = build.Latest();   // a "refresh" button
    /// </code>
    /// </example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation. It must honour the token it is given.</param>
    /// <returns>A function that runs the operation and cancels the previous in-flight call.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <c>null</c>.</exception>
    public static Func<CancellationToken, Task<T>> Latest<T>(this Func<CancellationToken, Task<T>> operation)
    {
        Check.NotNull(operation);

        LatestSwitch latest = new LatestSwitch();

        return cancellationToken => latest.Run(operation, cancellationToken);
    }

    private static TaskCompletionSource<T> CreateCompletion<T>()
    {
        return new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    // The in-flight entry is cleared *before* the shared task completes, so a continuation of that task
    // that calls again starts a fresh run instead of getting the finished one back.
    private static async Task RunFlightAsync<T>(
        Func<Task<T>> operation,
        TaskCompletionSource<T> completion,
        Action onFinished)
    {
        T result;
        try
        {
            result = await operation().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            onFinished();
            completion.TrySetException(exception);
            return;
        }

        onFinished();
        completion.TrySetResult(result);
    }

    /// <summary>
    /// Tracks the newest call for <c>Latest</c>. Each call owns a linked token source; the call releases it when
    /// it completes and a superseding call takes a second hold while it cancels, so the source is disposed
    /// exactly once, after both are done, and <c>Cancel</c> never touches a disposed source.
    /// </summary>
    private sealed class LatestSwitch
    {
        private readonly object _gate = new object();
        private LinkedCancellation? _current;

        public Task<T> Run<T>(Func<CancellationToken, Task<T>> start, CancellationToken cancellationToken)
        {
            LinkedCancellation call = new LinkedCancellation(cancellationToken);
            LinkedCancellation? previous;
            lock (_gate)
            {
                previous = _current;
                _current = call;
                previous?.Retain();
            }

            if (previous is not null)
            {
                try
                {
                    previous.Cancel();
                }
                finally
                {
                    previous.Release();
                }
            }

            return RunAsync(start, call);
        }

        private async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> start, LinkedCancellation call)
        {
            try
            {
                return await start(call.Token).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    if (ReferenceEquals(_current, call))
                    {
                        _current = null;
                    }
                }

                call.Release();
            }
        }
    }

    private sealed class LinkedCancellation
    {
        private readonly CancellationTokenSource _source;
        private int _holds = 1;

        public LinkedCancellation(CancellationToken cancellationToken)
        {
            _source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        }

        public CancellationToken Token => _source.Token;

        public void Retain()
        {
            Interlocked.Increment(ref _holds);
        }

        public void Cancel()
        {
            _source.Cancel();
        }

        public void Release()
        {
            if (Interlocked.Decrement(ref _holds) == 0)
            {
                _source.Dispose();
            }
        }
    }
}
