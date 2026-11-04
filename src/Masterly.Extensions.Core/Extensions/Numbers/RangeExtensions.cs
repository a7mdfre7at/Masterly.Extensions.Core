namespace System;

/// <summary>
/// Makes C# ranges enumerable, so you can write <c>foreach (int i in 0..10)</c>.
/// </summary>
public static class RangeExtensions
{
    /// <summary>
    /// Enumerates the integers in the range. Like slicing, the end is exclusive: <c>0..3</c> yields 0, 1, 2.
    /// A range whose start is not below its end yields nothing.
    /// </summary>
    /// <param name="range">The range. Both ends must count from the start (no <c>^</c>, no open end).</param>
    /// <returns>An allocation-free enumerator.</returns>
    /// <exception cref="NotSupportedException">The range uses <c>^</c> or has an open end, so it has no fixed bounds.</exception>
    public static RangeEnumerator GetEnumerator(this Range range)
    {
        if (range.Start.IsFromEnd || range.End.IsFromEnd)
        {
            throw new NotSupportedException(
                $"Cannot enumerate '{range}': use fixed bounds such as 0..10, not '^' or an open end.");
        }

        return new RangeEnumerator(range.Start.Value, range.End.Value);
    }

    /// <summary>
    /// Enumerates the integers of a <see cref="Range"/>. Returned by <see cref="GetEnumerator(Range)"/>.
    /// </summary>
    public struct RangeEnumerator
    {
        private readonly int _end;
        private int _current;

        internal RangeEnumerator(int start, int end)
        {
            _current = start - 1;
            _end = end;
        }

        /// <summary>
        /// Gets the current number.
        /// </summary>
        public readonly int Current => _current;

        /// <summary>
        /// Moves to the next number.
        /// </summary>
        /// <returns><c>true</c> while numbers remain.</returns>
        public bool MoveNext()
        {
            return ++_current < _end;
        }
    }
}
