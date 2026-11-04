using System.Collections.Generic;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for <see cref="Exception"/>.
/// </summary>
public static partial class ExceptionExtensions
{
    private const string DefaultMessageSeparator = " --> ";

    /// <summary>
    /// Joins the messages of the exception and all its inner exceptions, including every branch of an
    /// <see cref="AggregateException"/>. Good for one-line log entries.
    /// </summary>
    /// <example>"Could not save order --> Connection refused"</example>
    /// <param name="exception">The exception.</param>
    /// <param name="separator">The text between messages.</param>
    /// <returns>All messages, outermost first.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> or <paramref name="separator"/> is <c>null</c>.</exception>
    public static string GetAllMessages(this Exception exception, string separator = DefaultMessageSeparator)
    {
        Check.NotNull(exception);
        Check.NotNull(separator);

        // An AggregateException's own message just repeats its inner messages, so it is skipped.
        IEnumerable<string> messages = EnumerateExceptions(exception)
            .Where(current => current is not AggregateException)
            .Select(current => current.Message);

        return string.Join(separator, messages);
    }

    /// <summary>
    /// Finds the first exception of type <typeparamref name="TException"/> in the chain (the exception itself,
    /// its inner exceptions, and every branch of an <see cref="AggregateException"/>).
    /// </summary>
    /// <example><c>if (ex.FindInnerException&lt;TimeoutException&gt;() is { } timeout) { ... }</c></example>
    /// <typeparam name="TException">The exception type to find.</typeparam>
    /// <param name="exception">The exception.</param>
    /// <returns>The first match, or <c>null</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <c>null</c>.</exception>
    public static TException? FindInnerException<TException>(this Exception exception)
        where TException : Exception
    {
        Check.NotNull(exception);

        return EnumerateExceptions(exception).OfType<TException>().FirstOrDefault();
    }

    private static IEnumerable<Exception> EnumerateExceptions(Exception root)
    {
        Stack<Exception> pending = new Stack<Exception>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            Exception current = pending.Pop();
            yield return current;

            IEnumerable<Exception> children = current is AggregateException aggregate
                ? aggregate.InnerExceptions
                : current.InnerException is { } inner ? new[] { inner } : Enumerable.Empty<Exception>();

            foreach (Exception child in children.Reverse())
            {
                pending.Push(child);
            }
        }
    }
}
