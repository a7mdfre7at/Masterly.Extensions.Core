using System.Diagnostics;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Collections.Generic;

public static partial class EnumerableExtensions
{
    /// <summary>
    /// Pairs every item with where the loop is, for progress bars and status lines in command-line tools:
    /// <code>
    /// foreach (var (file, progress) in files.WithProgress())
    /// {
    ///     Console.Write($"\r{progress.Percent:0}%  ~{progress.EstimatedRemaining} left   ");
    ///     Convert(file);
    /// }
    /// </code>
    /// The elapsed time is measured when each item is handed out, so the estimate reflects how long the loop body
    /// took for the previous items. Sequences whose count is not known up front (anything that is not an
    /// <see cref="ICollection{T}"/> or <see cref="IReadOnlyCollection{T}"/>) are buffered first.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The items.</param>
    /// <returns>Each item with its progress snapshot, lazily.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    public static IEnumerable<(T Item, EnumerationProgress Progress)> WithProgress<T>(this IEnumerable<T> source)
    {
        Check.NotNull(source);

        return WithProgressIterator(source);
    }

    private static IEnumerable<(T Item, EnumerationProgress Progress)> WithProgressIterator<T>(IEnumerable<T> source)
    {
        IReadOnlyList<T> items = source as IReadOnlyList<T> ?? source.ToList();
        Stopwatch clock = Stopwatch.StartNew();

        for (int index = 0; index < items.Count; index++)
        {
            yield return (items[index], new EnumerationProgress(index, items.Count, clock.Elapsed));
        }
    }
}
