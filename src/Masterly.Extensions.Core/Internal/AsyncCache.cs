using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Caches the tasks of an async function per argument. Concurrent callers share one in-flight call,
/// and failed calls (including a function that throws before returning a task) are evicted so the next call retries.
/// The time-to-live counts from when a call completes successfully; an in-flight call never expires.
/// So a call that never completes blocks its argument for as long as the cache lives: every later caller waits on
/// it and the sweep never removes it. Callers who need a bound put a timeout inside the function
/// (for example <c>x => LoadAsync(x).WithTimeout(10.Seconds())</c>); the timeout fails the call, which evicts it.
/// A time-to-live too large to add to the clock behaves as infinite.
/// Expired entries are removed when their key is requested again and by an opportunistic sweep that runs
/// during calls (at most once per time-to-live, checked every <see cref="PruneCheckInterval"/> calls), so keys
/// that are never requested again do not stay in memory. There is no timer.
/// Expiry uses a monotonic <see cref="Stopwatch"/> by default, so clock changes do not affect it.
/// </summary>
internal sealed class AsyncCache<T, TResult>
{
    /// <summary>
    /// How many calls pass between checks for whether a sweep of expired entries is due.
    /// </summary>
    public const int PruneCheckInterval = 64;

    private const long NeverExpires = long.MaxValue;

    private readonly Func<T, Task<TResult>> _function;
    private readonly long _timeToLiveTicks;
    private readonly Func<TimeSpan> _elapsed;
    private readonly Func<NullSafeKey<T>, Entry> _createEntry;
    private readonly ConcurrentDictionary<NullSafeKey<T>, Entry> _entries =
        new ConcurrentDictionary<NullSafeKey<T>, Entry>(new NullSafeKeyComparer<T>((IEqualityComparer<T>?)null));

    private int _calls;
    private long _nextPruneAt;

    public AsyncCache(Func<T, Task<TResult>> function, TimeSpan timeToLive)
        : this(function, timeToLive, CreateMonotonicClock())
    {
    }

    /// <summary>
    /// Creates a cache that reads the time from <paramref name="elapsed"/>, which must never go backwards.
    /// </summary>
    public AsyncCache(Func<T, Task<TResult>> function, TimeSpan timeToLive, Func<TimeSpan> elapsed)
    {
        _function = function;
        _timeToLiveTicks = timeToLive == Timeout.InfiniteTimeSpan ? NeverExpires : timeToLive.Ticks;
        _elapsed = elapsed;
        _createEntry = key => new Entry(entry => Start(key.Value, entry));
        _nextPruneAt = AddSaturated(Now(), _timeToLiveTicks);
    }

    /// <summary>
    /// Gets the number of cached entries, expired or not.
    /// </summary>
    public int Count => _entries.Count;

    public async Task<TResult> GetAsync(T argument)
    {
        NullSafeKey<T> key = new NullSafeKey<T>(argument);
        PruneIfDue();

        while (true)
        {
            Entry entry = _entries.GetOrAdd(key, _createEntry);
            if (entry.HasExpired(Now()))
            {
                Remove(key, entry);
                continue;
            }

            try
            {
                return await entry.Call.ConfigureAwait(false);
            }
            catch
            {
                // Not swallowed: the failure is rethrown; only the cache entry is dropped so the next call retries.
                Remove(key, entry);
                throw;
            }
        }
    }

    private static Func<TimeSpan> CreateMonotonicClock()
    {
        Stopwatch clock = Stopwatch.StartNew();
        return () => clock.Elapsed;
    }

    private static long AddSaturated(long now, long timeToLiveTicks)
    {
        return timeToLiveTicks >= NeverExpires - now ? NeverExpires : now + timeToLiveTicks;
    }

    private Task<TResult> Start(T argument, Entry entry)
    {
        Task<TResult> task = _function(argument);
        if (_timeToLiveTicks != NeverExpires)
        {
            // The time-to-live starts when the call succeeds, so a slow in-flight call is shared, never expired.
            _ = task.ContinueWith(
                _ => entry.ExpireAt(AddSaturated(Now(), _timeToLiveTicks)),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnRanToCompletion | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        return task;
    }

    private long Now()
    {
        return _elapsed().Ticks;
    }

    // Sweeps expired entries of keys that may never be requested again. It runs inside a call, at most once per
    // time-to-live; the compare-exchange on _nextPruneAt lets only one caller sweep.
    private void PruneIfDue()
    {
        if (_timeToLiveTicks == NeverExpires || Interlocked.Increment(ref _calls) % PruneCheckInterval != 0)
        {
            return;
        }

        long now = Now();
        long due = Interlocked.Read(ref _nextPruneAt);
        if (now < due || Interlocked.CompareExchange(ref _nextPruneAt, AddSaturated(now, _timeToLiveTicks), due) != due)
        {
            return;
        }

        foreach (KeyValuePair<NullSafeKey<T>, Entry> pair in _entries)
        {
            if (pair.Value.HasExpired(now))
            {
                Remove(pair.Key, pair.Value);
            }
        }
    }

    // Removes the entry only if it is still the same one, so a fresh entry added by another caller survives.
    private void Remove(NullSafeKey<T> key, Entry entry)
    {
        ((ICollection<KeyValuePair<NullSafeKey<T>, Entry>>)_entries).Remove(
            new KeyValuePair<NullSafeKey<T>, Entry>(key, entry));
    }

    private sealed class Entry
    {
        private readonly Lazy<Task<TResult>> _call;
        private long _expiresAt = NeverExpires;

        public Entry(Func<Entry, Task<TResult>> start)
        {
            _call = new Lazy<Task<TResult>>(() => start(this), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        // Starts the call on first access. A synchronous throw from the function is rethrown here.
        public Task<TResult> Call => _call.Value;

        public bool HasExpired(long now)
        {
            return Interlocked.Read(ref _expiresAt) <= now;
        }

        public void ExpireAt(long expiresAt)
        {
            Interlocked.Exchange(ref _expiresAt, expiresAt);
        }
    }
}
