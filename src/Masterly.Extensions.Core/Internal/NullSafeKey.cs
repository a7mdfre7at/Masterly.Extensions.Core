using System.Collections.Generic;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Wraps a key so that <c>null</c> can be stored in a <see cref="Dictionary{TKey, TValue}"/> or
/// <see cref="SortedDictionary{TKey, TValue}"/>. Tree structures often use a <c>null</c> parent key for roots.
/// </summary>
internal readonly struct NullSafeKey<T>
{
    public NullSafeKey(T value)
    {
        Value = value;
    }

    public T Value { get; }
}

/// <summary>
/// Compares <see cref="NullSafeKey{T}"/> values through an inner comparer; <c>null</c> sorts first
/// and equals only <c>null</c>.
/// </summary>
internal sealed class NullSafeKeyComparer<T> : IEqualityComparer<NullSafeKey<T>>, IComparer<NullSafeKey<T>>
{
    private const int NullHashCode = 0;

    private readonly IEqualityComparer<T>? _equalityComparer;
    private readonly IComparer<T>? _comparer;

    public NullSafeKeyComparer(IEqualityComparer<T>? equalityComparer)
    {
        _equalityComparer = equalityComparer ?? EqualityComparer<T>.Default;
    }

    public NullSafeKeyComparer(IComparer<T>? comparer)
    {
        _comparer = comparer ?? Comparer<T>.Default;
    }

    public bool Equals(NullSafeKey<T> x, NullSafeKey<T> y)
    {
        if (x.Value is null || y.Value is null)
        {
            return x.Value is null && y.Value is null;
        }

        return _equalityComparer is not null
            ? _equalityComparer.Equals(x.Value, y.Value)
            : Compare(x, y) == 0;
    }

    public int GetHashCode(NullSafeKey<T> obj)
    {
        if (obj.Value is null)
        {
            return NullHashCode;
        }

        return _equalityComparer is not null ? _equalityComparer.GetHashCode(obj.Value) : obj.Value.GetHashCode();
    }

    public int Compare(NullSafeKey<T> x, NullSafeKey<T> y)
    {
        if (x.Value is null || y.Value is null)
        {
            return (x.Value is null ? 0 : 1) - (y.Value is null ? 0 : 1);
        }

        IComparer<T> comparer = _comparer ?? Comparer<T>.Default;
        return comparer.Compare(x.Value, y.Value);
    }
}
