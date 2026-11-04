using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Rounding a <see cref="DateTime"/> to an interval: <c>time.RoundTo(15.Minutes())</c>.
/// </summary>
public static partial class DateTimeExtensions
{
    /// <summary>
    /// Rounds to the nearest multiple of <paramref name="interval"/>; a midpoint rounds up. The
    /// <see cref="DateTime.Kind"/> is kept.
    /// </summary>
    /// <remarks>
    /// Multiples are counted from <see cref="DateTime.MinValue"/> (0001-01-01 00:00), so intervals that divide a
    /// day evenly (15 minutes, 1 hour, 1 day, ...) align with the clock and the calendar. An interval such as
    /// 7 days does not align with weeks; use <see cref="StartOfWeek(DateTime, DayOfWeek)"/> for that.
    /// </remarks>
    /// <example>
    /// <c>10:07</c>.RoundTo(15.Minutes()) → <c>10:00</c>; <c>10:08</c> → <c>10:15</c>;
    /// <c>10:07:30</c>.RoundTo(15.Minutes()) → <c>10:15</c> (midpoint rounds up).
    /// </example>
    /// <param name="value">The moment to round.</param>
    /// <param name="interval">The interval. Must be positive.</param>
    /// <returns>The nearest multiple of the interval.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero or negative, or the
    /// result is after <see cref="DateTime.MaxValue"/>.</exception>
    public static DateTime RoundTo(this DateTime value, TimeSpan interval)
    {
        long intervalTicks = TickRounding.ValidateInterval(interval, nameof(interval));

        return new DateTime(TickRounding.Round(value.Ticks, intervalTicks), value.Kind);
    }

    /// <summary>
    /// Rounds down to the previous multiple of <paramref name="interval"/> (or returns the value when it is
    /// already a multiple). The <see cref="DateTime.Kind"/> is kept. Multiples are counted from
    /// <see cref="DateTime.MinValue"/>, so intervals that divide a day evenly align with the clock.
    /// </summary>
    /// <example><c>10:08</c>.FloorTo(15.Minutes()) → <c>10:00</c>.</example>
    /// <param name="value">The moment to round.</param>
    /// <param name="interval">The interval. Must be positive.</param>
    /// <returns>The largest multiple of the interval that is not after the value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero or negative.</exception>
    public static DateTime FloorTo(this DateTime value, TimeSpan interval)
    {
        long intervalTicks = TickRounding.ValidateInterval(interval, nameof(interval));

        return new DateTime(TickRounding.Floor(value.Ticks, intervalTicks), value.Kind);
    }

    /// <summary>
    /// Rounds up to the next multiple of <paramref name="interval"/> (or returns the value when it is already a
    /// multiple). The <see cref="DateTime.Kind"/> is kept. Multiples are counted from
    /// <see cref="DateTime.MinValue"/>, so intervals that divide a day evenly align with the clock.
    /// </summary>
    /// <example><c>10:01</c>.CeilingTo(15.Minutes()) → <c>10:15</c>.</example>
    /// <param name="value">The moment to round.</param>
    /// <param name="interval">The interval. Must be positive.</param>
    /// <returns>The smallest multiple of the interval that is not before the value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero or negative, or the
    /// result is after <see cref="DateTime.MaxValue"/>.</exception>
    public static DateTime CeilingTo(this DateTime value, TimeSpan interval)
    {
        long intervalTicks = TickRounding.ValidateInterval(interval, nameof(interval));

        return new DateTime(TickRounding.Ceiling(value.Ticks, intervalTicks), value.Kind);
    }
}
