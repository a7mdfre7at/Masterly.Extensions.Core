using System.Globalization;

namespace System;

/// <summary>
/// Extension methods for <see cref="DateTime"/>. Nothing here reads the system clock:
/// methods that need "now" take it as an argument, so results are predictable and testable.
/// Every method keeps the <see cref="DateTime.Kind"/> of its input.
/// </summary>
public static class DateTimeExtensions
{
    private const double DaysPerMonth = 30.44;
    private const double DaysPerYear = 365.25;
    private const int DaysPerWeek = 7;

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
