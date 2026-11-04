using System.Globalization;

namespace System.Collections.Generic;

/// <summary>
/// Where a loop is, as reported by <see cref="EnumerableExtensions.WithProgress{T}(IEnumerable{T})"/>:
/// the item's position, the elapsed time, and an estimate of the time remaining.
/// </summary>
public readonly struct EnumerationProgress : IEquatable<EnumerationProgress>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EnumerationProgress"/> struct.
    /// </summary>
    /// <param name="index">The zero-based position of the current item.</param>
    /// <param name="total">The total number of items.</param>
    /// <param name="elapsed">The time since enumeration started.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="total"/> is negative, or <paramref name="index"/> is not below it.
    /// </exception>
    public EnumerationProgress(int index, int total, TimeSpan elapsed)
    {
        if (total < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(total), total, "The total cannot be negative.");
        }

        if (index < 0 || index >= total)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The index must be within the total.");
        }

        Index = index;
        Total = total;
        Elapsed = elapsed;
    }

    /// <summary>Gets the zero-based position of the current item.</summary>
    public int Index { get; }

    /// <summary>Gets the total number of items.</summary>
    public int Total { get; }

    /// <summary>Gets the time since enumeration started, measured when the current item was handed out.</summary>
    public TimeSpan Elapsed { get; }

    /// <summary>Gets the number of items handed out before the current one.</summary>
    public int Completed => Index;

    /// <summary>Gets the number of items still to come after the current one.</summary>
    public int Remaining => Total - Index - 1;

    /// <summary>Gets the completed share, from 0 for the first item to just below 1 for the last.</summary>
    public double Fraction => (double)Index / Total;

    /// <summary>Gets the completed share as a percentage, 0 to 100.</summary>
    public double Percent => Fraction * 100;

    /// <summary>Gets a value indicating whether the current item is the last one.</summary>
    public bool IsLast => Index == Total - 1;

    /// <summary>
    /// Gets the estimated time until the loop finishes, assuming the remaining items take as long on
    /// average as the completed ones. <c>null</c> for the first item, when there is nothing to extrapolate from.
    /// </summary>
    public TimeSpan? EstimatedRemaining
    {
        get
        {
            if (Completed == 0)
            {
                return null;
            }

            double perItem = (double)Elapsed.Ticks / Completed;
            return TimeSpan.FromTicks((long)(perItem * (Total - Completed)));
        }
    }

    /// <summary>Compares two snapshots.</summary>
    /// <param name="left">The first snapshot.</param>
    /// <param name="right">The second snapshot.</param>
    /// <returns><c>true</c> if equal.</returns>
    public static bool operator ==(EnumerationProgress left, EnumerationProgress right)
    {
        return left.Equals(right);
    }

    /// <summary>Compares two snapshots.</summary>
    /// <param name="left">The first snapshot.</param>
    /// <param name="right">The second snapshot.</param>
    /// <returns><c>true</c> if different.</returns>
    public static bool operator !=(EnumerationProgress left, EnumerationProgress right)
    {
        return !left.Equals(right);
    }

    /// <inheritdoc />
    public bool Equals(EnumerationProgress other)
    {
        return Index == other.Index && Total == other.Total && Elapsed == other.Elapsed;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is EnumerationProgress other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return HashCode.Combine(Index, Total, Elapsed);
    }

    /// <summary>
    /// Describes the position for a status line: <c>"3/10 (30%), 1.2s elapsed, ~2.8s left"</c>.
    /// </summary>
    /// <returns>The description, formatted with the invariant culture.</returns>
    public override string ToString()
    {
        string head = string.Format(
            CultureInfo.InvariantCulture,
            "{0}/{1} ({2:0}%), {3} elapsed",
            Index + 1,
            Total,
            Percent,
            Describe(Elapsed));

        return EstimatedRemaining is { } remaining ? $"{head}, ~{Describe(remaining)} left" : head;
    }

    private static string Describe(TimeSpan span)
    {
        if (span < TimeSpan.FromSeconds(1))
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0}ms", span.TotalMilliseconds);
        }

        if (span < TimeSpan.FromMinutes(1))
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0}s", span.TotalSeconds);
        }

        return string.Format(CultureInfo.InvariantCulture, "{0:0}m {1:00}s", Math.Floor(span.TotalMinutes), span.Seconds);
    }
}
