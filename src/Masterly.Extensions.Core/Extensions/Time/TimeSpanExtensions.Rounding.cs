using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Rounding a <see cref="TimeSpan"/> to an interval: <c>elapsed.RoundTo(1.Seconds())</c>.
/// </summary>
public static partial class TimeSpanExtensions
{
    /// <summary>
    /// Rounds to the nearest multiple of <paramref name="interval"/>; a midpoint rounds away from zero,
    /// so negative durations round symmetrically (<c>-90s</c> → <c>-2min</c>, <c>+90s</c> → <c>+2min</c>).
    /// </summary>
    /// <example><c>TimeSpan.FromSeconds(100).RoundTo(1.Minutes())</c> → <c>00:02:00</c>.</example>
    /// <param name="value">The duration to round.</param>
    /// <param name="interval">The interval. Must be positive.</param>
    /// <returns>The nearest multiple of the interval.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero or negative.</exception>
    /// <exception cref="OverflowException">The result is outside the <see cref="TimeSpan"/> range.</exception>
    public static TimeSpan RoundTo(this TimeSpan value, TimeSpan interval)
    {
        long intervalTicks = TickRounding.ValidateInterval(interval, nameof(interval));

        return new TimeSpan(TickRounding.Round(value.Ticks, intervalTicks));
    }

    /// <summary>
    /// Rounds toward negative infinity to a multiple of <paramref name="interval"/>: <c>100s</c> → <c>1min</c>,
    /// <c>-100s</c> → <c>-2min</c>.
    /// </summary>
    /// <param name="value">The duration to round.</param>
    /// <param name="interval">The interval. Must be positive.</param>
    /// <returns>The largest multiple of the interval that is not greater than the value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero or negative.</exception>
    /// <exception cref="OverflowException">The result is below <see cref="TimeSpan.MinValue"/>.</exception>
    public static TimeSpan FloorTo(this TimeSpan value, TimeSpan interval)
    {
        long intervalTicks = TickRounding.ValidateInterval(interval, nameof(interval));

        return new TimeSpan(TickRounding.Floor(value.Ticks, intervalTicks));
    }

    /// <summary>
    /// Rounds toward positive infinity to a multiple of <paramref name="interval"/>: <c>100s</c> → <c>2min</c>,
    /// <c>-100s</c> → <c>-1min</c>.
    /// </summary>
    /// <param name="value">The duration to round.</param>
    /// <param name="interval">The interval. Must be positive.</param>
    /// <returns>The smallest multiple of the interval that is not less than the value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero or negative.</exception>
    /// <exception cref="OverflowException">The result is above <see cref="TimeSpan.MaxValue"/>.</exception>
    public static TimeSpan CeilingTo(this TimeSpan value, TimeSpan interval)
    {
        long intervalTicks = TickRounding.ValidateInterval(interval, nameof(interval));

        return new TimeSpan(TickRounding.Ceiling(value.Ticks, intervalTicks));
    }
}
