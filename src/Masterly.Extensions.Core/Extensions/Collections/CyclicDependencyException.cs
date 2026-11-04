using System.Linq;

namespace System.Collections.Generic;

/// <summary>
/// Thrown by <see cref="EnumerableExtenstions.TopologicalSort{T}"/> when the dependencies form a cycle.
/// </summary>
public sealed class CyclicDependencyException : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CyclicDependencyException"/> class.
    /// </summary>
    /// <param name="cycle">The items in the cycle; the first item is repeated at the end.</param>
    public CyclicDependencyException(IReadOnlyList<object> cycle)
        : base($"Cyclic dependency detected: {string.Join(" -> ", (cycle ?? Array.Empty<object>()).Select(item => item.ToString()))}")
    {
        Cycle = cycle ?? Array.Empty<object>();
    }

    /// <summary>
    /// Gets the items in the cycle, in dependency order. The first item is repeated at the end.
    /// </summary>
    public IReadOnlyList<object> Cycle { get; }
}
