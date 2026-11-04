using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    private const string CsvLineBreak = "\r\n";
    private const char CsvQuote = '"';
    private const char FormulaGuard = '\'';
    private static readonly char[] FormulaStarters = { '=', '+', '-', '@', '\t', '\r' };
    private static readonly char[] CsvCharactersNeedingQuotes = { CsvQuote, '\r', '\n' };

    /// <summary>
    /// Produces an endless sequence: the seed, then <paramref name="next"/> applied again and again.
    /// Combine with <c>Take</c> or <c>TakeWhile</c>.
    /// </summary>
    /// <example>
    /// <c>1.Iterate(x => x * 2).Take(5)</c> yields 1, 2, 4, 8, 16;
    /// <c>start.Iterate(d => d.AddMonths(1)).TakeWhile(d => d &lt;= end)</c> walks month by month.
    /// </example>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="seed">The first value.</param>
    /// <param name="next">Computes the next value from the current one.</param>
    /// <returns>The infinite sequence, computed lazily.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="next"/> is <c>null</c>.</exception>
    public static IEnumerable<T> Iterate<T>(this T seed, Func<T, T> next)
    {
        Check.NotNull(next);

        return IterateIterator(seed, next);
    }

    /// <summary>
    /// Returns every intermediate result of an accumulation — running totals, running maximums, ...
    /// </summary>
    /// <example><c>new[] { 1, 2, 3, 4 }.Scan((sum, x) => sum + x)</c> yields 1, 3, 6, 10.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="accumulator">Combines (accumulated so far, next item).</param>
    /// <returns>The first item, then each accumulated value. Empty for an empty sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="accumulator"/> is <c>null</c>.</exception>
    public static IEnumerable<T> Scan<T>(this IEnumerable<T> source, Func<T, T, T> accumulator)
    {
        Check.NotNull(source);
        Check.NotNull(accumulator);

        return ScanIterator(source, accumulator);
    }

    /// <summary>
    /// Returns every intermediate result of an accumulation that starts from <paramref name="seed"/>.
    /// </summary>
    /// <example><c>orders.Scan(0m, (balance, o) => balance + o.Amount)</c> yields the balance after each order.</example>
    /// <typeparam name="TSource">The item type.</typeparam>
    /// <typeparam name="TAccumulate">The accumulated type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="seed">The starting value (not itself returned).</param>
    /// <param name="accumulator">Combines (accumulated so far, next item).</param>
    /// <returns>One accumulated value per item.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="accumulator"/> is <c>null</c>.</exception>
    public static IEnumerable<TAccumulate> Scan<TSource, TAccumulate>(
        this IEnumerable<TSource> source,
        TAccumulate seed,
        Func<TAccumulate, TSource, TAccumulate> accumulator)
    {
        Check.NotNull(source);
        Check.NotNull(accumulator);

        return ScanIterator(source, seed, accumulator);
    }

    /// <summary>
    /// Slides a window of <paramref name="size"/> items over the sequence, one item at a time.
    /// </summary>
    /// <example><c>readings.Window(3).Select(w => w.Average())</c> is a 3-point moving average.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="size">The window size. Must be at least 1.</param>
    /// <returns>Each full window, as its own list. Empty when the sequence is shorter than <paramref name="size"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is below 1.</exception>
    public static IEnumerable<IReadOnlyList<T>> Window<T>(this IEnumerable<T> source, int size)
    {
        Check.NotNull(source);
        Check.Positive(size);

        return WindowIterator(source, size);
    }

    /// <summary>
    /// Drops items equal to the item right before them: [1, 1, 2, 2, 2, 1] → [1, 2, 1].
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <returns>The sequence without consecutive duplicates.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<T> DistinctUntilChanged<T>(this IEnumerable<T> source)
    {
        return source.DistinctUntilChanged(item => item);
    }

    /// <summary>
    /// Drops items whose key equals the key of the item right before them — for example status events
    /// where only changes matter.
    /// </summary>
    /// <example><c>events.DistinctUntilChanged(e => e.Status)</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="source">The sequence.</param>
    /// <param name="keySelector">Returns the value to compare.</param>
    /// <param name="comparer">Compares keys; default equality if <c>null</c>.</param>
    /// <returns>The sequence without consecutive duplicates.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="keySelector"/> is <c>null</c>.</exception>
    public static IEnumerable<T> DistinctUntilChanged<T, TKey>(
        this IEnumerable<T> source,
        Func<T, TKey> keySelector,
        IEqualityComparer<TKey>? comparer = null)
    {
        Check.NotNull(source);
        Check.NotNull(keySelector);

        return DistinctUntilChangedIterator(source, keySelector, comparer ?? EqualityComparer<TKey>.Default);
    }

    /// <summary>
    /// Pairs every item of the sequence with every item of <paramref name="other"/>.
    /// </summary>
    /// <example><c>sizes.CartesianProduct(colors)</c> yields (S, Red), (S, Blue), (M, Red), ...</example>
    /// <typeparam name="T1">The first item type.</typeparam>
    /// <typeparam name="T2">The second item type.</typeparam>
    /// <param name="source">The first sequence.</param>
    /// <param name="other">The second sequence. Enumerated once.</param>
    /// <returns>All pairs, in order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="other"/> is <c>null</c>.</exception>
    public static IEnumerable<(T1 First, T2 Second)> CartesianProduct<T1, T2>(
        this IEnumerable<T1> source,
        IEnumerable<T2> other)
    {
        return source.CartesianProduct(other, (first, second) => (first, second));
    }

    /// <summary>
    /// Combines every item of the sequence with every item of <paramref name="other"/>.
    /// </summary>
    /// <typeparam name="T1">The first item type.</typeparam>
    /// <typeparam name="T2">The second item type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="source">The first sequence.</param>
    /// <param name="other">The second sequence. Enumerated once.</param>
    /// <param name="resultSelector">Combines a pair.</param>
    /// <returns>One result per pair, in order.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static IEnumerable<TResult> CartesianProduct<T1, T2, TResult>(
        this IEnumerable<T1> source,
        IEnumerable<T2> other,
        Func<T1, T2, TResult> resultSelector)
    {
        Check.NotNull(source);
        Check.NotNull(other);
        Check.NotNull(resultSelector);

        return CartesianProductIterator(source, other, resultSelector);
    }

    /// <summary>
    /// Writes the items as CSV (RFC 4180): a header row of property names, then one row per item.
    /// Fields with separators, quotes or line breaks are quoted; numbers use the invariant culture and dates ISO 8601.
    /// </summary>
    /// <example><c>File.WriteAllText("orders.csv", orders.ToCsv());</c></example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <param name="separator">The field separator.</param>
    /// <param name="protectFormulas">
    /// When <c>true</c> (the default), text that starts with =, +, -, @, tab or carriage return gets a leading
    /// apostrophe, so spreadsheets do not run it as a formula (CSV injection). Numbers are never changed.
    /// </param>
    /// <returns>The CSV text, with CRLF line breaks.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static string ToCsv<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(this IEnumerable<T> source, char separator = ',', bool protectFormulas = true)
    {
        Check.NotNull(source);

        PropertyInfo[] properties = typeof(T).GetProperties()
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .ToArray();

        StringBuilder csv = new StringBuilder();
        AppendCsvRow(csv, properties.Select(property => property.Name), separator, protectFormulas);

        foreach (T item in source)
        {
            IEnumerable<object?> values = properties.Select(property => property.GetValue(item));
            AppendCsvRow(csv, values, separator, protectFormulas);
        }

        return csv.ToString();
    }

    private static void AppendCsvRow(
        StringBuilder csv,
        IEnumerable<object?> values,
        char separator,
        bool protectFormulas)
    {
        string row = string.Join(
            separator.ToString(),
            values.Select(value => FormatCsvField(value, separator, protectFormulas)));

        csv.Append(row).Append(CsvLineBreak);
    }

    private static string FormatCsvField(object? value, char separator, bool protectFormulas)
    {
        string text = QueryStringFormatter.FormatValue(value);

        if (protectFormulas && value is string && text.Length > 0 && Array.IndexOf(FormulaStarters, text[0]) >= 0)
        {
            text = $"{FormulaGuard}{text}";
        }

        bool needsQuotes = text.IndexOf(separator) >= 0 || text.IndexOfAny(CsvCharactersNeedingQuotes) >= 0;
        if (!needsQuotes)
        {
            return text;
        }

        string escapedQuotes = text.Replace(CsvQuote.ToString(), $"{CsvQuote}{CsvQuote}");
        return $"{CsvQuote}{escapedQuotes}{CsvQuote}";
    }

    private static IEnumerable<T> IterateIterator<T>(T seed, Func<T, T> next)
    {
        T current = seed;
        while (true)
        {
            yield return current;
            current = next(current);
        }
    }

    private static IEnumerable<T> ScanIterator<T>(IEnumerable<T> source, Func<T, T, T> accumulator)
    {
        using IEnumerator<T> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            yield break;
        }

        T accumulated = enumerator.Current;
        yield return accumulated;

        while (enumerator.MoveNext())
        {
            accumulated = accumulator(accumulated, enumerator.Current);
            yield return accumulated;
        }
    }

    private static IEnumerable<TAccumulate> ScanIterator<TSource, TAccumulate>(
        IEnumerable<TSource> source,
        TAccumulate seed,
        Func<TAccumulate, TSource, TAccumulate> accumulator)
    {
        TAccumulate accumulated = seed;
        foreach (TSource item in source)
        {
            accumulated = accumulator(accumulated, item);
            yield return accumulated;
        }
    }

    private static IEnumerable<IReadOnlyList<T>> WindowIterator<T>(IEnumerable<T> source, int size)
    {
        Queue<T> window = new Queue<T>(size);
        foreach (T item in source)
        {
            window.Enqueue(item);
            if (window.Count > size)
            {
                window.Dequeue();
            }

            if (window.Count == size)
            {
                yield return window.ToArray();
            }
        }
    }

    private static IEnumerable<T> DistinctUntilChangedIterator<T, TKey>(
        IEnumerable<T> source,
        Func<T, TKey> keySelector,
        IEqualityComparer<TKey> comparer)
    {
        bool isFirst = true;

        // '!' is safe: previousKey is only compared after the first item has assigned a real key.
        TKey previousKey = default!;

        foreach (T item in source)
        {
            TKey key = keySelector(item);
            if (isFirst || !comparer.Equals(previousKey, key))
            {
                yield return item;
            }

            isFirst = false;
            previousKey = key;
        }
    }

    private static IEnumerable<TResult> CartesianProductIterator<T1, T2, TResult>(
        IEnumerable<T1> source,
        IEnumerable<T2> other,
        Func<T1, T2, TResult> resultSelector)
    {
        List<T2> others = other.ToList();
        foreach (T1 first in source)
        {
            foreach (T2 second in others)
            {
                yield return resultSelector(first, second);
            }
        }
    }
}
