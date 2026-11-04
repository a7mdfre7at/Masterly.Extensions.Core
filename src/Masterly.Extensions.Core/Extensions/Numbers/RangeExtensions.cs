using System.Collections.Generic;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Makes C# ranges enumerable and queryable:
/// <code>
/// foreach (int i in 0..10) { }                                     // 0 to 9
/// foreach (int i in (0..100).Step(5)) { }                          // 0, 5, 10, ... 95
/// var squares = from i in 0..10 where i % 2 == 0 select i * i;     // LINQ query syntax
/// var grid = from x in 0..3 from y in 0..3 select (x, y);          // nested ranges
/// </code>
/// Like slicing, the end is exclusive. Both ends must count from the start (no <c>^</c>, no open end).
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
        (int start, int end) = GetBounds(range);

        return new RangeEnumerator(start, end);
    }

    /// <summary>
    /// Enumerates the range with a step. A negative step counts down from the start towards the end:
    /// <c>(10..0).Step(-3)</c> yields 10, 7, 4, 1.
    /// </summary>
    /// <param name="range">The range.</param>
    /// <param name="step">The increment. Cannot be zero.</param>
    /// <returns>The numbers from the start (inclusive) towards the end (exclusive).</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is zero.</exception>
    /// <exception cref="NotSupportedException">The range has no fixed bounds.</exception>
    public static IEnumerable<int> Step(this Range range, int step)
    {
        (int start, int end) = GetBounds(range);
        if (step == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step cannot be zero.");
        }

        return Iterate(start, end, step);
    }

    /// <summary>
    /// Returns the range as a sequence, so any LINQ method can follow: <c>(1..6).AsEnumerable().Sum()</c>.
    /// </summary>
    /// <param name="range">The range.</param>
    /// <returns>The numbers from the start (inclusive) to the end (exclusive).</returns>
    /// <exception cref="NotSupportedException">The range has no fixed bounds.</exception>
    public static IEnumerable<int> AsEnumerable(this Range range)
    {
        return range.Step(1);
    }

    /// <summary>
    /// Projects each number. Enables <c>from i in 0..10 select i * i</c>.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="range">The range.</param>
    /// <param name="selector">The projection.</param>
    /// <returns>The projected values.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="selector"/> is <c>null</c>.</exception>
    /// <exception cref="NotSupportedException">The range has no fixed bounds.</exception>
    public static IEnumerable<TResult> Select<TResult>(this Range range, Func<int, TResult> selector)
    {
        Check.NotNull(selector);
        IEnumerable<int> numbers = range.AsEnumerable();

        return SelectIterator(numbers, selector);
    }

    /// <summary>
    /// Filters the numbers. Enables <c>from i in 0..10 where i % 2 == 0 select i</c>.
    /// </summary>
    /// <param name="range">The range.</param>
    /// <param name="predicate">The filter.</param>
    /// <returns>The matching numbers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is <c>null</c>.</exception>
    /// <exception cref="NotSupportedException">The range has no fixed bounds.</exception>
    public static IEnumerable<int> Where(this Range range, Func<int, bool> predicate)
    {
        Check.NotNull(predicate);
        IEnumerable<int> numbers = range.AsEnumerable();

        return WhereIterator(numbers, predicate);
    }

    /// <summary>
    /// Combines each number with an inner range. Enables <c>from x in 0..3 from y in 0..x select (x, y)</c>.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="range">The outer range.</param>
    /// <param name="innerRangeSelector">Returns the inner range for an outer number.</param>
    /// <param name="resultSelector">Combines (outer, inner).</param>
    /// <returns>The combined values.</returns>
    /// <exception cref="ArgumentNullException">A selector is <c>null</c>.</exception>
    /// <exception cref="NotSupportedException">A range has no fixed bounds.</exception>
    public static IEnumerable<TResult> SelectMany<TResult>(
        this Range range,
        Func<int, Range> innerRangeSelector,
        Func<int, int, TResult> resultSelector)
    {
        Check.NotNull(innerRangeSelector);

        return range.SelectMany(outer => innerRangeSelector(outer).AsEnumerable(), resultSelector);
    }

    /// <summary>
    /// Combines each number with an inner sequence. Enables <c>from i in 0..3 from name in names select ...</c>.
    /// </summary>
    /// <typeparam name="TCollection">The inner item type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="range">The outer range.</param>
    /// <param name="collectionSelector">Returns the inner sequence for an outer number.</param>
    /// <param name="resultSelector">Combines (outer, inner).</param>
    /// <returns>The combined values.</returns>
    /// <exception cref="ArgumentNullException">A selector is <c>null</c>.</exception>
    /// <exception cref="NotSupportedException">The range has no fixed bounds.</exception>
    public static IEnumerable<TResult> SelectMany<TCollection, TResult>(
        this Range range,
        Func<int, IEnumerable<TCollection>> collectionSelector,
        Func<int, TCollection, TResult> resultSelector)
    {
        Check.NotNull(collectionSelector);
        Check.NotNull(resultSelector);
        IEnumerable<int> numbers = range.AsEnumerable();

        return SelectManyIterator(numbers, collectionSelector, resultSelector);
    }

    private static (int Start, int End) GetBounds(Range range)
    {
        if (range.Start.IsFromEnd || range.End.IsFromEnd)
        {
            throw new NotSupportedException(
                $"Cannot enumerate '{range}': use fixed bounds such as 0..10, not '^' or an open end.");
        }

        return (range.Start.Value, range.End.Value);
    }

    private static IEnumerable<int> Iterate(int start, int end, int step)
    {
        // long avoids overflow when stepping past int.MaxValue.
        for (long current = start; step > 0 ? current < end : current > end; current += step)
        {
            yield return (int)current;
        }
    }

    private static IEnumerable<TResult> SelectIterator<TResult>(IEnumerable<int> numbers, Func<int, TResult> selector)
    {
        foreach (int number in numbers)
        {
            yield return selector(number);
        }
    }

    private static IEnumerable<int> WhereIterator(IEnumerable<int> numbers, Func<int, bool> predicate)
    {
        foreach (int number in numbers)
        {
            if (predicate(number))
            {
                yield return number;
            }
        }
    }

    private static IEnumerable<TResult> SelectManyIterator<TCollection, TResult>(
        IEnumerable<int> numbers,
        Func<int, IEnumerable<TCollection>> collectionSelector,
        Func<int, TCollection, TResult> resultSelector)
    {
        foreach (int number in numbers)
        {
            foreach (TCollection item in collectionSelector(number))
            {
                yield return resultSelector(number, item);
            }
        }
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
