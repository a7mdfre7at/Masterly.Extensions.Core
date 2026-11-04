using System;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// A thread-safe, run-once value holder used by <c>Memoize</c>. Like <see cref="Lazy{T}"/> with
/// <c>ExecutionAndPublication</c>, but without the generic constraint that <see cref="Lazy{T}"/> puts on
/// <typeparamref name="T"/> for trimming, and a failed computation is not cached.
/// </summary>
internal sealed class MemoCell<T>
{
    private readonly object _gate = new object();
    private Func<T>? _factory;
    private T _value = default!;

    public MemoCell(Func<T> factory)
    {
        _factory = factory;
    }

    public T Value
    {
        get
        {
            lock (_gate)
            {
                if (_factory is { } factory)
                {
                    _value = factory();
                    _factory = null;
                }

                return _value;
            }
        }
    }
}
