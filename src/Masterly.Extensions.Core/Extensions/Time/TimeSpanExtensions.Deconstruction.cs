namespace System;

/// <summary>
/// Deconstruction of a <see cref="TimeSpan"/>: <c>var (hours, minutes, seconds) = elapsed;</c>.
/// </summary>
public static partial class TimeSpanExtensions
{
    /// <summary>
    /// Deconstructs into hours, minutes and seconds. Whole days are folded into the hours
    /// (<c>1.02:30:00</c> → <c>(26, 30, 0)</c>), so the three parts always describe the whole duration to the
    /// second. Negative durations give negative parts.
    /// </summary>
    /// <example><c>var (hours, minutes, seconds) = stopwatch.Elapsed;</c></example>
    /// <param name="span">The duration.</param>
    /// <param name="hours">The total whole hours, including the days.</param>
    /// <param name="minutes">The minutes component, -59 to 59.</param>
    /// <param name="seconds">The seconds component, -59 to 59.</param>
    public static void Deconstruct(this TimeSpan span, out int hours, out int minutes, out int seconds)
    {
        hours = (int)span.TotalHours;
        minutes = span.Minutes;
        seconds = span.Seconds;
    }

    /// <summary>
    /// Deconstructs into days, hours, minutes and seconds (<c>1.02:30:00</c> → <c>(1, 2, 30, 0)</c>).
    /// Negative durations give negative parts.
    /// </summary>
    /// <param name="span">The duration.</param>
    /// <param name="days">The days component.</param>
    /// <param name="hours">The hours component, -23 to 23.</param>
    /// <param name="minutes">The minutes component, -59 to 59.</param>
    /// <param name="seconds">The seconds component, -59 to 59.</param>
    public static void Deconstruct(
        this TimeSpan span,
        out int days,
        out int hours,
        out int minutes,
        out int seconds)
    {
        days = span.Days;
        hours = span.Hours;
        minutes = span.Minutes;
        seconds = span.Seconds;
    }
}
