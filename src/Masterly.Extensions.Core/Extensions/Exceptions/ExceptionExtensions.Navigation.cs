using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.ExceptionServices;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <remarks>
/// Navigation: <c>GetRootCause</c> digs to the innermost exception, <c>GetAllExceptions</c> lists the whole
/// chain, and <c>Rethrow</c> throws a stored exception without losing its stack trace.
/// </remarks>
public static partial class ExceptionExtensions
{
    /// <summary>
    /// Returns the innermost exception: the one that was thrown first and has no inner exception of its own.
    /// For an <see cref="AggregateException"/> the first inner exception is followed.
    /// </summary>
    /// <example><c>ex.GetRootCause().Message</c> → "Connection refused" (the last message in the chain)</example>
    /// <param name="exception">The exception.</param>
    /// <returns>The innermost exception, or <paramref name="exception"/> itself when it has none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <c>null</c>.</exception>
    public static Exception GetRootCause(this Exception exception)
    {
        Check.NotNull(exception);

        Exception current = exception;
        while (GetFirstInner(current) is { } inner)
        {
            current = inner;
        }

        return current;
    }

    /// <summary>
    /// Returns the exception and every inner exception, outermost first, depth-first, including every branch
    /// of an <see cref="AggregateException"/>.
    /// </summary>
    /// <example><c>ex.GetAllExceptions().Count</c> → 2 for an exception with one inner exception</example>
    /// <param name="exception">The exception.</param>
    /// <returns>The chain, starting with <paramref name="exception"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <c>null</c>.</exception>
    public static IReadOnlyList<Exception> GetAllExceptions(this Exception exception)
    {
        Check.NotNull(exception);

        return EnumerateExceptions(exception).ToList();
    }

    /// <summary>
    /// Throws the exception again with its original stack trace intact, which a plain <c>throw exception;</c>
    /// would reset. Use it for an exception that was stored and is thrown later, outside its <c>catch</c> block:
    /// <code>
    /// Exception? failure = null;
    /// try { Run(); } catch (Exception ex) { failure = ex; }
    /// Cleanup();
    /// failure?.Rethrow();
    /// </code>
    /// </summary>
    /// <param name="exception">The exception to throw.</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <c>null</c>.</exception>
    [DoesNotReturn]
    public static void Rethrow(this Exception exception)
    {
        Check.NotNull(exception);

#if NET5_0_OR_GREATER
        ExceptionDispatchInfo.Throw(exception);
#else
        ExceptionDispatchInfo.Capture(exception).Throw();

        // Never reached: Throw() does not return, but netstandard2.1 does not declare that, and the compiler
        // requires a [DoesNotReturn] method to end in a throw.
        throw exception;
#endif
    }

    private static Exception? GetFirstInner(Exception exception)
    {
        return exception is AggregateException aggregate
            ? aggregate.InnerExceptions.FirstOrDefault()
            : exception.InnerException;
    }
}
