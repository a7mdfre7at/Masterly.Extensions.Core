using System;
using System.Diagnostics;
using System.Threading;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Leading-and-trailing throttle: runs immediately, then at most once more at the end of each interval.
/// The action always runs outside the lock.
/// </summary>
internal sealed class Throttler
{
    private readonly Action _action;
    private readonly TimeSpan _interval;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _gate = new object();
    private TimeSpan? _lastRun;
    private bool _trailingScheduled;
    private Timer? _timer;

    public Throttler(Action action, TimeSpan interval)
    {
        _action = action;
        _interval = interval;
    }

    public void Invoke()
    {
        bool runNow = false;

        lock (_gate)
        {
            TimeSpan now = _clock.Elapsed;
            if (_lastRun is null || now - _lastRun.Value >= _interval)
            {
                _lastRun = now;
                runNow = true;
            }
            else if (!_trailingScheduled)
            {
                _trailingScheduled = true;
                _timer ??= new Timer(_ => RunTrailing(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                _timer.Change(_interval - (now - _lastRun.Value), Timeout.InfiniteTimeSpan);
            }
        }

        if (runNow)
        {
            _action();
        }
    }

    private void RunTrailing()
    {
        lock (_gate)
        {
            _trailingScheduled = false;
            _lastRun = _clock.Elapsed;
        }

        _action();
    }
}
