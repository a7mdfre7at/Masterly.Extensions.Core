namespace System;

public static partial class TimeSpanExtensions
{
    /// <summary>Static extension members for <see cref="TimeSpan"/>.</summary>
    extension(TimeSpan)
    {
        /// <summary>
        /// Creates a duration from a number of weeks, the one factory <see cref="TimeSpan"/> is missing:
        /// <c>TimeSpan.FromWeeks(2)</c> is 14 days.
        /// </summary>
        /// <param name="weeks">The number of weeks; fractions are allowed.</param>
        /// <returns>The duration.</returns>
        /// <exception cref="OverflowException">The result does not fit in a <see cref="TimeSpan"/>.</exception>
        public static TimeSpan FromWeeks(double weeks)
        {
            return weeks.Weeks();
        }
    }
}
