using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Fluent <see cref="TimeSpan"/> creation: <c>5.Minutes()</c>, <c>1.5.Hours()</c>, <c>2.Days().Before(now)</c>.
/// </summary>
public static partial class TimeSpanExtensions
{
    private const int DaysPerWeek = 7;

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> milliseconds.</summary>
    /// <param name="value">The number of milliseconds.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Milliseconds(this int value) => TimeSpan.FromMilliseconds(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> seconds.</summary>
    /// <param name="value">The number of seconds.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Seconds(this int value) => TimeSpan.FromSeconds(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> minutes.</summary>
    /// <param name="value">The number of minutes.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Minutes(this int value) => TimeSpan.FromMinutes(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> hours.</summary>
    /// <param name="value">The number of hours.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Hours(this int value) => TimeSpan.FromHours(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> days.</summary>
    /// <param name="value">The number of days.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Days(this int value) => TimeSpan.FromDays(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> weeks.</summary>
    /// <param name="value">The number of weeks.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Weeks(this int value) => TimeSpan.FromDays((double)value * DaysPerWeek);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> milliseconds.</summary>
    /// <param name="value">The number of milliseconds.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Milliseconds(this double value) => TimeSpan.FromMilliseconds(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> seconds.</summary>
    /// <param name="value">The number of seconds.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Seconds(this double value) => TimeSpan.FromSeconds(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> minutes.</summary>
    /// <param name="value">The number of minutes.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Minutes(this double value) => TimeSpan.FromMinutes(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> hours.</summary>
    /// <param name="value">The number of hours.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Hours(this double value) => TimeSpan.FromHours(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> days.</summary>
    /// <param name="value">The number of days.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Days(this double value) => TimeSpan.FromDays(value);

    /// <summary>Creates a <see cref="TimeSpan"/> of <paramref name="value"/> weeks.</summary>
    /// <param name="value">The number of weeks.</param>
    /// <returns>The time span.</returns>
    public static TimeSpan Weeks(this double value) => TimeSpan.FromDays(value * DaysPerWeek);

    /// <summary>
    /// Describes the duration in words: <c>"1 day, 2 hours, 30 minutes"</c>. Zero is <c>"0 seconds"</c>;
    /// negative durations start with "minus". <c>"...".ToTimeSpan()</c> reads it back.
    /// </summary>
    /// <param name="span">The duration.</param>
    /// <param name="maxUnits">The most units to show, largest first (smaller ones are dropped, not rounded):
    /// <c>ToHumanString(2)</c> → <c>"1 day, 2 hours"</c>.</param>
    /// <returns>The description.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxUnits"/> is below 1.</exception>
    public static string ToHumanString(this TimeSpan span, int maxUnits = int.MaxValue)
    {
        Check.Positive(maxUnits);

        return DurationText.Format(span, maxUnits);
    }

    /// <summary>
    /// Gets the moment that is this long before <paramref name="moment"/>: <c>2.Hours().Before(now)</c>.
    /// </summary>
    /// <param name="span">The time span.</param>
    /// <param name="moment">The reference moment.</param>
    /// <returns><paramref name="moment"/> minus the span.</returns>
    public static DateTime Before(this TimeSpan span, DateTime moment) => moment - span;

    /// <summary>
    /// Gets the moment that is this long after <paramref name="moment"/>: <c>30.Minutes().After(now)</c>.
    /// </summary>
    /// <param name="span">The time span.</param>
    /// <param name="moment">The reference moment.</param>
    /// <returns><paramref name="moment"/> plus the span.</returns>
    public static DateTime After(this TimeSpan span, DateTime moment) => moment + span;

    /// <summary>
    /// Gets the moment that is this long before <paramref name="moment"/>.
    /// </summary>
    /// <param name="span">The time span.</param>
    /// <param name="moment">The reference moment.</param>
    /// <returns><paramref name="moment"/> minus the span.</returns>
    public static DateTimeOffset Before(this TimeSpan span, DateTimeOffset moment) => moment - span;

    /// <summary>
    /// Gets the moment that is this long after <paramref name="moment"/>.
    /// </summary>
    /// <param name="span">The time span.</param>
    /// <param name="moment">The reference moment.</param>
    /// <returns><paramref name="moment"/> plus the span.</returns>
    public static DateTimeOffset After(this TimeSpan span, DateTimeOffset moment) => moment + span;
}
