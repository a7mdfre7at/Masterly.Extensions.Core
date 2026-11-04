using System;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Rounds a tick count to a multiple of an interval. Shared by the <see cref="DateTime"/> and
/// <see cref="TimeSpan"/> rounding extensions. Works on the remainder instead of <see cref="Math.Abs(long)"/>
/// so <see cref="long.MinValue"/> ticks can be handled; a result outside the <see cref="long"/> range throws
/// <see cref="OverflowException"/> instead of wrapping.
/// </summary>
internal static class TickRounding
{
    /// <summary>Rounds to the nearest multiple; a midpoint rounds away from zero.</summary>
    public static long Round(long ticks, long intervalTicks)
    {
        long quotient = ticks / intervalTicks;
        long remainder = ticks % intervalTicks;
        if (remainder == 0)
        {
            return ticks;
        }

        long distance = remainder < 0 ? -remainder : remainder;
        bool roundsAway = distance >= intervalTicks - distance;
        return checked((quotient + (roundsAway ? Math.Sign(ticks) : 0)) * intervalTicks);
    }

    /// <summary>Rounds toward negative infinity.</summary>
    public static long Floor(long ticks, long intervalTicks)
    {
        long quotient = ticks / intervalTicks;
        long remainder = ticks % intervalTicks;
        return checked((remainder < 0 ? quotient - 1 : quotient) * intervalTicks);
    }

    /// <summary>Rounds toward positive infinity.</summary>
    public static long Ceiling(long ticks, long intervalTicks)
    {
        long quotient = ticks / intervalTicks;
        long remainder = ticks % intervalTicks;
        return checked((remainder > 0 ? quotient + 1 : quotient) * intervalTicks);
    }

    /// <summary>Throws when the interval is zero or negative.</summary>
    public static long ValidateInterval(TimeSpan interval, string parameterName)
    {
        if (interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(parameterName, interval, "The interval must be positive.");
        }

        return interval.Ticks;
    }
}
