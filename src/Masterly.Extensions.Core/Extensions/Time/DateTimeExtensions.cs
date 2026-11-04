using System.Collections.Generic;
using System.Globalization;

namespace System;

/// <summary>
/// Extension methods for <see cref="DateTime"/>. Nothing here reads the system clock:
/// methods that need "now" take it as an argument, so results are predictable and testable.
/// Every method keeps the <see cref="DateTime.Kind"/> of its input.
/// </summary>
public static partial class DateTimeExtensions
{
    private const double DaysPerMonth = 30.44;
    private const double DaysPerYear = 365.25;
    private const int DaysPerWeek = 7;
    private const int MonthsPerQuarter = 3;

    /// <summary>Gets midnight at the start of the day.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The date at 00:00:00.</returns>
    public static DateTime StartOfDay(this DateTime date) => date.Date;

    /// <summary>Gets the last tick of the day (23:59:59.9999999).</summary>
    /// <param name="date">The date.</param>
    /// <returns>The end of the day.</returns>
    public static DateTime EndOfDay(this DateTime date) => date.Date.AddTicks(TimeSpan.TicksPerDay - 1);

    /// <summary>
    /// Gets the start of the week that contains the date.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <param name="firstDayOfWeek">The day weeks start on. Defaults to Monday (ISO 8601).</param>
    /// <returns>Midnight on the first day of the week.</returns>
    public static DateTime StartOfWeek(this DateTime date, DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        int daysSinceStart = ((int)date.DayOfWeek - (int)firstDayOfWeek + DaysPerWeek) % DaysPerWeek;
        return date.Date.AddDays(-daysSinceStart);
    }

    /// <summary>
    /// Gets the last tick of the week that contains the date.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <param name="firstDayOfWeek">The day weeks start on. Defaults to Monday (ISO 8601).</param>
    /// <returns>The end of the last day of the week.</returns>
    public static DateTime EndOfWeek(this DateTime date, DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        return date.StartOfWeek(firstDayOfWeek).AddDays(DaysPerWeek - 1).EndOfDay();
    }

    /// <summary>Gets midnight on the first day of the month.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The start of the month.</returns>
    public static DateTime StartOfMonth(this DateTime date) => new DateTime(date.Year, date.Month, 1, 0, 0, 0, date.Kind);

    /// <summary>Gets the last tick of the last day of the month.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The end of the month.</returns>
    public static DateTime EndOfMonth(this DateTime date)
    {
        int lastDay = DateTime.DaysInMonth(date.Year, date.Month);
        return new DateTime(date.Year, date.Month, lastDay, 0, 0, 0, date.Kind).EndOfDay();
    }

    /// <summary>Gets midnight on January 1st.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The start of the year.</returns>
    public static DateTime StartOfYear(this DateTime date) => new DateTime(date.Year, 1, 1, 0, 0, 0, date.Kind);

    /// <summary>Gets the last tick of December 31st.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The end of the year.</returns>
    public static DateTime EndOfYear(this DateTime date) => new DateTime(date.Year, 12, 31, 0, 0, 0, date.Kind).EndOfDay();

    /// <summary>Gets the calendar quarter, 1 to 4.</summary>
    /// <param name="date">The date.</param>
    /// <returns>1 for January–March, 2 for April–June, 3 for July–September, 4 for October–December.</returns>
    public static int Quarter(this DateTime date) => ((date.Month - 1) / MonthsPerQuarter) + 1;

    /// <summary>
    /// Gets the ISO 8601 week number (weeks start on Monday; week 1 contains the first Thursday of the year).
    /// Around New Year the week can belong to the neighbouring year: 2027-01-01 is in week 53 of 2026.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <returns>The week number, 1 to 53.</returns>
    public static int WeekOfYear(this DateTime date) => ISOWeek.GetWeekOfYear(date);

    /// <summary>
    /// Gets the next date that falls on <paramref name="dayOfWeek"/>, always after this date
    /// (a Friday's next Friday is a week later). The time of day is kept.
    /// </summary>
    /// <example><c>today.Next(DayOfWeek.Friday)</c></example>
    /// <param name="date">The date.</param>
    /// <param name="dayOfWeek">The day to find.</param>
    /// <returns>The next such date, 1 to 7 days later.</returns>
    public static DateTime Next(this DateTime date, DayOfWeek dayOfWeek)
    {
        int daysAhead = ((int)dayOfWeek - (int)date.DayOfWeek + DaysPerWeek) % DaysPerWeek;
        return date.AddDays(daysAhead == 0 ? DaysPerWeek : daysAhead);
    }

    /// <summary>
    /// Gets the previous date that fell on <paramref name="dayOfWeek"/>, always before this date.
    /// The time of day is kept.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <param name="dayOfWeek">The day to find.</param>
    /// <returns>The previous such date, 1 to 7 days earlier.</returns>
    public static DateTime Previous(this DateTime date, DayOfWeek dayOfWeek)
    {
        int daysBack = ((int)date.DayOfWeek - (int)dayOfWeek + DaysPerWeek) % DaysPerWeek;
        return date.AddDays(-(daysBack == 0 ? DaysPerWeek : daysBack));
    }

    /// <summary>
    /// Checks whether the date falls on a Saturday or Sunday.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <returns><c>true</c> on weekends.</returns>
    public static bool IsWeekend(this DateTime date)
    {
        return date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
    }

    /// <summary>
    /// Adds working days (Monday to Friday), skipping weekends. Negative values go back in time.
    /// Public holidays are not known and are counted as working days.
    /// </summary>
    /// <example>Friday <c>.AddBusinessDays(1)</c> returns the next Monday.</example>
    /// <param name="date">The start date.</param>
    /// <param name="days">How many working days to add.</param>
    /// <returns>The resulting date, with the same time of day.</returns>
    public static DateTime AddBusinessDays(this DateTime date, int days)
    {
        int step = Math.Sign(days);
        int remaining = Math.Abs(days);
        DateTime result = date;

        while (remaining > 0)
        {
            result = result.AddDays(step);
            if (!result.IsWeekend())
            {
                remaining--;
            }
        }

        return result;
    }

    /// <summary>
    /// Computes the age in whole years on <paramref name="today"/>. A Feb 29 birthday counts on Feb 28 in other years.
    /// </summary>
    /// <param name="birthDate">The date of birth.</param>
    /// <param name="today">The date to measure on (pass "today" from your clock).</param>
    /// <returns>The age in completed years.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="today"/> is before <paramref name="birthDate"/>.</exception>
    public static int Age(this DateTime birthDate, DateTime today)
    {
        if (today.Date < birthDate.Date)
        {
            throw new ArgumentOutOfRangeException(nameof(today), today, "The reference date is before the birth date.");
        }

        int age = today.Year - birthDate.Year;
        return birthDate.Date.AddYears(age) > today.Date ? age - 1 : age;
    }

    /// <summary>
    /// Describes the date relative to <paramref name="reference"/> in English:
    /// "just now", "5 minutes ago", "yesterday", "in 3 days", "2 years ago", ...
    /// </summary>
    /// <example><c>comment.CreatedAt.ToRelativeTime(DateTime.UtcNow)</c></example>
    /// <param name="value">The date to describe.</param>
    /// <param name="reference">"Now". Use the same <see cref="DateTime.Kind"/> as <paramref name="value"/>.</param>
    /// <returns>The relative description.</returns>
    public static string ToRelativeTime(this DateTime value, DateTime reference)
    {
        TimeSpan difference = reference - value;
        bool isPast = difference >= TimeSpan.Zero;
        TimeSpan distance = difference.Duration();

        if (distance < 45.Seconds())
        {
            return "just now";
        }

        if (distance >= 22.Hours() && distance < 36.Hours())
        {
            return isPast ? "yesterday" : "tomorrow";
        }

        string amount = DescribeDistance(distance);
        return isPast ? $"{amount} ago" : $"in {amount}";
    }

    /// <summary>
    /// Walks from this moment to <paramref name="end"/> one day at a time, keeping the start's time of day.
    /// Every step that is not after <paramref name="end"/> is included. For whole calendar days, pass dates
    /// without a time (<c>start.Date.To(end.Date)</c>), which includes both ends.
    /// </summary>
    /// <example><c>foreach (DateTime day in start.Date.To(end.Date)) { ... }</c></example>
    /// <param name="start">The first date.</param>
    /// <param name="end">The last date (inclusive).</param>
    /// <returns>The dates. Empty when <paramref name="end"/> is before <paramref name="start"/>.</returns>
    public static IEnumerable<DateTime> To(this DateTime start, DateTime end)
    {
        return start.To(end, TimeSpan.FromDays(1));
    }

    /// <summary>
    /// Walks from this date to <paramref name="end"/> in steps of <paramref name="step"/>, both ends included
    /// when the steps land on <paramref name="end"/>.
    /// </summary>
    /// <example><c>start.To(start.AddHours(2), 30.Minutes())</c> yields 5 times: 0:00, 0:30, 1:00, 1:30, 2:00.</example>
    /// <param name="start">The first moment.</param>
    /// <param name="end">The last moment (inclusive).</param>
    /// <param name="step">The distance between moments. Must be positive.</param>
    /// <returns>The moments. Empty when <paramref name="end"/> is before <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is zero or negative.</exception>
    public static IEnumerable<DateTime> To(this DateTime start, DateTime end, TimeSpan step)
    {
        if (step <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be positive.");
        }

        return StepIterator(start, end, step);
    }

    private static IEnumerable<DateTime> StepIterator(DateTime start, DateTime end, TimeSpan step)
    {
        DateTime current = start;
        while (current <= end)
        {
            yield return current;
            if (DateTime.MaxValue - current < step)
            {
                yield break;
            }

            current += step;
        }
    }

    private static string DescribeDistance(TimeSpan distance)
    {
        if (distance < 90.Seconds())
        {
            return "a minute";
        }

        if (distance < 45.Minutes())
        {
            return Plural(distance.TotalMinutes, "minutes");
        }

        if (distance < 90.Minutes())
        {
            return "an hour";
        }

        if (distance < 22.Hours())
        {
            return Plural(distance.TotalHours, "hours");
        }

        if (distance < 26.Days())
        {
            return Plural(distance.TotalDays, "days");
        }

        if (distance < 45.Days())
        {
            return "a month";
        }

        if (distance < 320.Days())
        {
            return Plural(distance.TotalDays / DaysPerMonth, "months");
        }

        return distance < 548.Days() ? "a year" : Plural(distance.TotalDays / DaysPerYear, "years");
    }

    private static string Plural(double amount, string unit)
    {
        int rounded = Math.Max(2, (int)Math.Round(amount, MidpointRounding.AwayFromZero));
        return $"{rounded.ToString(CultureInfo.InvariantCulture)} {unit}";
    }
}
