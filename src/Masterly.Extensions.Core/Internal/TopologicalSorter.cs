using System;
using System.Collections.Generic;
using System.Linq;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Depth-first topological sort with an explicit stack, so deep dependency chains cannot overflow the call stack.
/// </summary>
internal sealed class TopologicalSorter<T>
    where T : notnull
{
    private readonly Func<T, IEnumerable<T>?> _dependenciesSelector;
    private readonly IEqualityComparer<T> _comparer;
    private readonly Dictionary<T, bool> _isFinished;
    private readonly List<T> _sorted = new List<T>();
    private readonly List<T> _path = new List<T>();
    private readonly Stack<(T Item, IEnumerator<T> Dependencies)> _stack =
        new Stack<(T Item, IEnumerator<T> Dependencies)>();

    public TopologicalSorter(Func<T, IEnumerable<T>?> dependenciesSelector, IEqualityComparer<T>? comparer)
    {
        _dependenciesSelector = dependenciesSelector;
        _comparer = comparer ?? EqualityComparer<T>.Default;
        _isFinished = new Dictionary<T, bool>(_comparer);
    }

    public IReadOnlyList<T> Sort(IEnumerable<T> source)
    {
        try
        {
            foreach (T item in source)
            {
                if (!_isFinished.ContainsKey(item))
                {
                    Visit(item);
                }
            }

            return _sorted;
        }
        finally
        {
            DisposeOpenEnumerators();
        }
    }

    private void Visit(T root)
    {
        Enter(root);

        while (_stack.Count > 0)
        {
            (T item, IEnumerator<T> dependencies) = _stack.Peek();
            if (dependencies.MoveNext())
            {
                VisitDependency(dependencies.Current);
                continue;
            }

            dependencies.Dispose();
            _stack.Pop();
            _path.RemoveAt(_path.Count - 1);
            _isFinished[item] = true;
            _sorted.Add(item);
        }
    }

    private void VisitDependency(T dependency)
    {
        if (!_isFinished.TryGetValue(dependency, out bool finished))
        {
            Enter(dependency);
            return;
        }

        if (!finished)
        {
            throw new CyclicDependencyException(DescribeCycle(dependency));
        }
    }

    private void Enter(T item)
    {
        _isFinished[item] = false;
        _path.Add(item);
        IEnumerable<T> dependencies = _dependenciesSelector(item) ?? Enumerable.Empty<T>();
        _stack.Push((item, dependencies.GetEnumerator()));
    }

    private List<object> DescribeCycle(T repeatedItem)
    {
        int cycleStart = _path.FindIndex(item => _comparer.Equals(item, repeatedItem));
        List<object> cycle = _path.Skip(cycleStart).Cast<object>().ToList();
        cycle.Add(repeatedItem);
        return cycle;
    }

    private void DisposeOpenEnumerators()
    {
        while (_stack.Count > 0)
        {
            _stack.Pop().Dependencies.Dispose();
        }
    }
}
