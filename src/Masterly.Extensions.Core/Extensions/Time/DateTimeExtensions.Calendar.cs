using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Calendar helpers for <see cref="DateTime"/>: quarters, same-period checks, business-day counting,
/// Unix time and "the second Tuesday of the month".
/// </summary>
public static partial class DateTimeExtensions
{
    private const int BusinessDaysPerWeek = 5;
    private const int MaxWeekdayOccurrence = 5;
    private const long UnixEpochTicks = 621355968000000000L;
    private const long UnixEpochSeconds = UnixEpochTicks / TimeSpan.TicksPerSecond;
    private const long UnixEpochMilliseconds = UnixEpochTicks / TimeSpan.TicksPerMillisecond;
    private const long MinUnixSeconds = -UnixEpochSeconds;
    private const long MinUnixMilliseconds = -UnixEpochMilliseconds;

    private static readonly long MaxUnixSeconds =
        (DateTime.MaxValue.Ticks / TimeSpan.TicksPerSecond) - UnixEpochSeconds;

    private static readonly long MaxUnixMilliseconds =
        (DateTime.MaxValue.Ticks / TimeSpan.TicksPerMillisecond) - UnixEpochMilliseconds;

    /// <summary>Gets midnight on the first day of the calendar quarter (January, April, July or October 1st).</summary>
    /// <param name="date">The date.</param>
    /// <returns>The start of the quarter, with the same <see cref="DateTime.Kind"/>.</returns>
    public static DateTime StartOfQuarter(this DateTime date)
    {
        int firstMonth = ((date.Quarter() - 1) * MonthsPerQuarter) + 1;
        return new DateTime(date.Year, firstMonth, 1, 0, 0, 0, date.Kind);
    }

    /// <summary>Gets the last tick of the calendar quarter (March, June, September or December 31st/30th).</summary>
    /// <param name="date">The date.</param>
    /// <returns>The end of the quarter, with the same <see cref="DateTime.Kind"/>.</returns>
    public static DateTime EndOfQuarter(this DateTime date)
    {
        return date.StartOfQuarter().AddMonths(MonthsPerQuarter - 1).EndOfMonth();
    }

    /// <summary>
    /// Checks whether two moments fall on the same calendar day. Only the date part is compared; the time of
    /// day and the <see cref="DateTime.Kind"/> are ignored, so convert both to the same zone first.
    /// </summary>
    /// <param name="date">The first moment.</param>
    /// <param name="other">The second moment.</param>
    /// <returns><c>true</c> when both have the same year, month and day.</returns>
    public static bool IsSameDay(this DateTime date, DateTime other) => date.Date == other.Date;

    /// <summary>
    /// Checks whether two moments fall in the same calendar month of the same year. The
    /// <see cref="DateTime.Kind"/> is ignored.
    /// </summary>
    /// <param name="date">The first moment.</param>
    /// <param name="other">The second moment.</param>
    /// <returns><c>true</c> when both have the same year and month.</returns>
    public static bool IsSameMonth(this DateTime date, DateTime other)
    {
        return date.Year == other.Year && date.Month == other.Month;
    }

    /// <summary>
    /// Checks whether two moments fall in the same week, with weeks starting on Monday (ISO 8601). The
    /// <see cref="DateTime.Kind"/> is ignored.
    /// </summary>
    /// <param name="date">The first moment.</param>
    /// <param name="other">The second moment.</param>
    /// <returns><c>true</c> when both are in the same Monday-to-Sunday week.</returns>
    public static bool IsSameWeek(this DateTime date, DateTime other)
    {
        return date.IsSameWeek(other, DayOfWeek.Monday);
    }

    /// <summary>
    /// Checks whether two moments fall in the same week, with weeks starting on
    /// <paramref name="firstDayOfWeek"/>. The <see cref="DateTime.Kind"/> is ignored.
    /// </summary>
    /// <param name="date">The first moment.</param>
    /// <param name="other">The second moment.</param>
    /// <param name="firstDayOfWeek">The day weeks start on.</param>
    /// <returns><c>true</c> when both are in the same week.</returns>
    public static bool IsSameWeek(this DateTime date, DateTime other, DayOfWeek firstDayOfWeek)
    {
        return date.StartOfWeek(firstDayOfWeek) == other.StartOfWeek(firstDayOfWeek);
    }

    /// <summary>
    /// Counts the working days (Monday to Friday) after <paramref name="start"/> up to and including
    /// <paramref name="end"/>; negative when <paramref name="end"/> is earlier
    /// (<c>a.BusinessDaysUntil(b) == -b.BusinessDaysUntil(a)</c>). Only the date parts are used.
    /// Public holidays are not known and are counted as working days. This is the inverse of
    /// <see cref="AddBusinessDays(DateTime, int)"/>: for a weekday <c>start</c>,
    /// <c>start.BusinessDaysUntil(start.AddBusinessDays(n)) == n</c>.
    /// </summary>
    /// <example>Friday <c>.BusinessDaysUntil(</c>next Monday<c>)</c> → <c>1</c>; Friday to Sunday → <c>0</c>.
    /// </example>
    /// <param name="start">The start date (not counted).</param>
    /// <param name="end">The end date (counted when it is a weekday).</param>
    /// <returns>The number of working days, zero for the same day.</returns>
    public static int BusinessDaysUntil(this DateTime start, DateTime end)
    {
        DateTime from = start.Date;
        DateTime to = end.Date;

        return to < from
            ? -CountWeekdaysAfter(to, from)
            : CountWeekdaysAfter(from, to);
    }

    /// <summary>
    /// Gets the seconds since the Unix epoch (1970-01-01 00:00:00 UTC), as <c>DateTimeOffset.ToUnixTimeSeconds</c>
    /// does. A <see cref="DateTimeKind.Local"/> value is converted to UTC first; an
    /// <see cref="DateTimeKind.Unspecified"/> value is treated as UTC (the machine's time zone is never used).
    /// Fractions of a second are dropped; moments before 1970 give negative numbers.
    /// </summary>
    /// <example>
    /// <c>new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Utc).ToUnixTimeSeconds()</c> → <c>1715774400</c>.
    /// </example>
    /// <param name="value">The moment.</param>
    /// <returns>The Unix timestamp in seconds.</returns>
    public static long ToUnixTimeSeconds(this DateTime value)
    {
        return (ToUtcTicks(value) / TimeSpan.TicksPerSecond) - UnixEpochSeconds;
    }

    /// <summary>
    /// Gets the milliseconds since the Unix epoch (1970-01-01 00:00:00 UTC). A <see cref="DateTimeKind.Local"/>
    /// value is converted to UTC first; an <see cref="DateTimeKind.Unspecified"/> value is treated as UTC (the
    /// machine's time zone is never used). Fractions of a millisecond are dropped.
    /// </summary>
    /// <param name="value">The moment.</param>
    /// <returns>The Unix timestamp in milliseconds.</returns>
    public static long ToUnixTimeMilliseconds(this DateTime value)
    {
        return (ToUtcTicks(value) / TimeSpan.TicksPerMillisecond) - UnixEpochMilliseconds;
    }

    /// <summary>
    /// Converts seconds since the Unix epoch to a UTC <see cref="DateTime"/>. The receiver is a <see cref="long"/>,
    /// and C# does not widen the receiver of an extension method, so an <see cref="int"/> literal needs an
    /// <c>L</c> suffix or a cast: <c>1715774400L.FromUnixTimeSeconds()</c>.
    /// </summary>
    /// <param name="seconds">The Unix timestamp in seconds.</param>
    /// <returns>The moment, with <see cref="DateTimeKind.Utc"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The result is outside the <see cref="DateTime"/> range.
    /// </exception>
    public static DateTime FromUnixTimeSeconds(this long seconds)
    {
        if (seconds < MinUnixSeconds || seconds > MaxUnixSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(seconds),
                seconds,
                "The timestamp is outside the DateTime range.");
        }

        return new DateTime(UnixEpochTicks + (seconds * TimeSpan.TicksPerSecond), DateTimeKind.Utc);
    }

    /// <summary>
    /// Converts milliseconds since the Unix epoch to a UTC <see cref="DateTime"/>: the number JavaScript's
    /// <c>Date.now()</c> gives. An <see cref="int"/> literal needs an <c>L</c> suffix or a cast.
    /// </summary>
    /// <param name="milliseconds">The Unix timestamp in milliseconds.</param>
    /// <returns>The moment, with <see cref="DateTimeKind.Utc"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The result is outside the <see cref="DateTime"/> range.
    /// </exception>
    public static DateTime FromUnixTimeMilliseconds(this long milliseconds)
    {
        if (milliseconds < MinUnixMilliseconds || milliseconds > MaxUnixMilliseconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(milliseconds),
                milliseconds,
                "The timestamp is outside the DateTime range.");
        }

        return new DateTime(UnixEpochTicks + (milliseconds * TimeSpan.TicksPerMillisecond), DateTimeKind.Utc);
    }

    /// <summary>
    /// Gets the n-th occurrence of a weekday in the date's month, at midnight: the second Tuesday, the first
    /// Friday, ... Every month has four of each weekday; <c>null</c> is returned when the fifth does not exist.
    /// </summary>
    /// <example><c>date.NthWeekdayOfMonth(DayOfWeek.Tuesday, 2)</c> → the second Tuesday of that month.</example>
    /// <param name="date">Any date in the month.</param>
    /// <param name="dayOfWeek">The weekday to find.</param>
    /// <param name="occurrence">Which occurrence, 1 to 5.</param>
    /// <returns>Midnight on that day with the same <see cref="DateTime.Kind"/>, or <c>null</c> when the month has
    /// no such occurrence.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="occurrence"/> is not between 1 and 5.</exception>
    public static DateTime? NthWeekdayOfMonth(this DateTime date, DayOfWeek dayOfWeek, int occurrence)
    {
        Check.InRange(occurrence, 1, MaxWeekdayOccurrence);

        DateTime firstOfMonth = date.StartOfMonth();
        int daysToFirst = ((int)dayOfWeek - (int)firstOfMonth.DayOfWeek + DaysPerWeek) % DaysPerWeek;
        int dayOfMonth = 1 + daysToFirst + ((occurrence - 1) * DaysPerWeek);

        return dayOfMonth > DateTime.DaysInMonth(date.Year, date.Month)
            ? null
            : firstOfMonth.AddDays(dayOfMonth - 1);
    }

    /// <summary>
    /// Gets the last occurrence of a weekday in the date's month, at midnight: the last Friday, ...
    /// </summary>
    /// <example><c>date.LastWeekdayOfMonth(DayOfWeek.Friday)</c> → the last Friday of that month.</example>
    /// <param name="date">Any date in the month.</param>
    /// <param name="dayOfWeek">The weekday to find.</param>
    /// <returns>Midnight on that day, with the same <see cref="DateTime.Kind"/>.</returns>
    public static DateTime LastWeekdayOfMonth(this DateTime date, DayOfWeek dayOfWeek)
    {
        DateTime lastOfMonth = date.EndOfMonth().Date;
        int daysBack = ((int)lastOfMonth.DayOfWeek - (int)dayOfWeek + DaysPerWeek) % DaysPerWeek;

        return lastOfMonth.AddDays(-daysBack);
    }

    private static long ToUtcTicks(DateTime value)
    {
        return value.Kind == DateTimeKind.Local ? value.ToUniversalTime().Ticks : value.Ticks;
    }

    /// <summary>Counts the weekdays in (<paramref name="from"/>, <paramref name="to"/>], both at midnight.</summary>
    private static int CountWeekdaysAfter(DateTime from, DateTime to)
    {
        int inclusive = CountWeekdaysBetween(from, to);
        return from.IsWeekend() ? inclusive : inclusive - 1;
    }

    /// <summary>Counts the weekdays in [<paramref name="first"/>, <paramref name="last"/>], both at midnight.</summary>
    private static int CountWeekdaysBetween(DateTime first, DateTime last)
    {
        int totalDays = (last - first).Days + 1;
        int fullWeeks = totalDays / DaysPerWeek;
        int count = fullWeeks * BusinessDaysPerWeek;

        for (int offset = fullWeeks * DaysPerWeek; offset < totalDays; offset++)
        {
            if (!first.AddDays(offset).IsWeekend())
            {
                count++;
            }
        }

        return count;
    }
}
