namespace System;

/// <summary>
/// Deconstruction of a <see cref="DateTime"/>: <c>var (year, month, day) = date;</c>.
/// </summary>
public static partial class DateTimeExtensions
{
    /// <summary>
    /// Deconstructs the date part: <c>var (year, month, day) = date;</c>.
    /// </summary>
    /// <remarks>
    /// .NET 8 and later ship this three-part deconstruction on <see cref="DateTime"/> itself; the compiler
    /// prefers that instance method, and this extension serves the netstandard2.1 build.
    /// </remarks>
    /// <param name="date">The date.</param>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="day">The day of the month.</param>
    public static void Deconstruct(this DateTime date, out int year, out int month, out int day)
    {
        year = date.Year;
        month = date.Month;
        day = date.Day;
    }

    /// <summary>
    /// Deconstructs the date and the time of day to the second:
    /// <c>var (year, month, day, hour, minute, second) = moment;</c>. Milliseconds and ticks are dropped.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="day">The day of the month.</param>
    /// <param name="hour">The hour, 0 to 23.</param>
    /// <param name="minute">The minute, 0 to 59.</param>
    /// <param name="second">The second, 0 to 59.</param>
    public static void Deconstruct(
        this DateTime date,
        out int year,
        out int month,
        out int day,
        out int hour,
        out int minute,
        out int second)
    {
        year = date.Year;
        month = date.Month;
        day = date.Day;
        hour = date.Hour;
        minute = date.Minute;
        second = date.Second;
    }
}
