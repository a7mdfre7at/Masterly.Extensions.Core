using System.Collections.Generic;
using System.Linq;
using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <remarks>
/// <c>Then</c> and <c>Catch</c> read like promises: <c>Then</c> runs the next step once a task succeeds and
/// <c>Catch</c> recovers from a failure, so a pipeline reads top to bottom instead of nesting <c>try</c> blocks:
/// <code>
/// Config config = await LoadAsync(path)
///     .Then(Parse)
///     .Catch&lt;ParseException, Config&gt;(ex => Config.Default);
/// </code>
/// A faulted or cancelled task skips every <c>Then</c> and reaches the first matching <c>Catch</c>; the original
/// exception propagates unchanged (no <see cref="AggregateException"/> wrapping).
/// <c>Catch</c> on a <see cref="Task{TResult}"/> names the exception type first and the result type second
/// (<c>task.Catch&lt;TimeoutException, int&gt;(ex => -1)</c>), because C# cannot infer just one of the two;
/// on a plain <see cref="Task"/> only the exception type is written:
/// <c>task.Catch&lt;TimeoutException&gt;(ex => ...)</c>.
/// </remarks>
public static partial class AsyncExtensions
{
    /// <summary>
    /// Maps the task's result once it succeeds: <c>await LoadAsync().Then(Parse)</c>.
    /// </summary>
    /// <typeparam name="T">The task's result type.</typeparam>
    /// <typeparam name="TResult">The mapped result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="next">Receives the result; runs only if <paramref name="task"/> succeeds.</param>
    /// <returns>A task holding the mapped result, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task<TResult> Then<T, TResult>(this Task<T> task, Func<T, TResult> next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Continues with another async step once the task succeeds, and flattens the result:
    /// <c>await GetUserAsync(id).Then(user => GetOrdersAsync(user))</c> is a <c>Task&lt;Order[]&gt;</c>,
    /// not a <c>Task&lt;Task&lt;Order[]&gt;&gt;</c>.
    /// </summary>
    /// <typeparam name="T">The task's result type.</typeparam>
    /// <typeparam name="TResult">The next step's result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="next">Receives the result and starts the next step; runs only if <paramref name="task"/>
    /// succeeds.</param>
    /// <returns>A task holding the next step's result, or the first failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task<TResult> Then<T, TResult>(this Task<T> task, Func<T, Task<TResult>> next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Continues with another async step once the task succeeds: <c>await GetUserAsync(id).Then(SaveAsync)</c>.
    /// </summary>
    /// <typeparam name="T">The task's result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="next">Receives the result and starts the next step; runs only if <paramref name="task"/>
    /// succeeds.</param>
    /// <returns>A task that completes when the next step completes, or holds the first failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task Then<T>(this Task<T> task, Func<T, Task> next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Runs an action with the task's result once it succeeds: <c>await GetUserAsync(id).Then(Cache)</c>.
    /// </summary>
    /// <typeparam name="T">The task's result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="next">Receives the result; runs only if <paramref name="task"/> succeeds.</param>
    /// <returns>A task that completes after the action, or holds the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task Then<T>(this Task<T> task, Action<T> next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Produces a value once the task succeeds: <c>int count = await ImportAsync().Then(() => importer.Count)</c>.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="next">Produces the result; runs only if <paramref name="task"/> succeeds.</param>
    /// <returns>A task holding the produced value, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task<TResult> Then<TResult>(this Task task, Func<TResult> next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Continues with an async step that produces a value once the task succeeds, and flattens the result:
    /// <c>Report report = await ImportAsync().Then(BuildReportAsync)</c>.
    /// </summary>
    /// <typeparam name="TResult">The next step's result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="next">Starts the next step; runs only if <paramref name="task"/> succeeds.</param>
    /// <returns>A task holding the next step's result, or the first failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task<TResult> Then<TResult>(this Task task, Func<Task<TResult>> next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Continues with another async step once the task succeeds: <c>await ImportAsync().Then(ReindexAsync)</c>.
    /// </summary>
    /// <param name="task">The task.</param>
    /// <param name="next">Starts the next step; runs only if <paramref name="task"/> succeeds.</param>
    /// <returns>A task that completes when the next step completes, or holds the first failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task Then(this Task task, Func<Task> next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Runs an action once the task succeeds: <c>await ImportAsync().Then(() => logger.LogInformation("Done"))</c>.
    /// </summary>
    /// <param name="task">The task.</param>
    /// <param name="next">The action; runs only if <paramref name="task"/> succeeds.</param>
    /// <returns>A task that completes after the action, or holds the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="next"/> is
    /// <c>null</c>.</exception>
    public static Task Then(this Task task, Action next)
    {
        Check.NotNull(task);
        Check.NotNull(next);

        return ThenCoreAsync(task, next);
    }

    /// <summary>
    /// Recovers from a failure of type <typeparamref name="TException"/> (or a derived type) with a replacement
    /// result: <c>int count = await CountAsync().Catch&lt;TimeoutException, int&gt;(ex => -1)</c>.
    /// Other exceptions propagate unchanged. Cancellation counts as a failure only when
    /// <typeparamref name="TException"/> is <see cref="OperationCanceledException"/> or one of its base types.
    /// </summary>
    /// <typeparam name="TException">The exception type to recover from.</typeparam>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="handler">Turns the exception into a result.</param>
    /// <returns>A task holding the original or the replacement result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="handler"/> is
    /// <c>null</c>.</exception>
    public static Task<T> Catch<TException, T>(this Task<T> task, Func<TException, T> handler)
        where TException : Exception
    {
        Check.NotNull(task);
        Check.NotNull(handler);

        return CatchCoreAsync(task, handler);
    }

    /// <summary>
    /// Handles a failure of type <typeparamref name="TException"/> (or a derived type) and completes normally:
    /// <c>await SendAsync().Catch&lt;HttpRequestException&gt;(ex => logger.LogWarning(ex, "Send failed"))</c>.
    /// Other exceptions propagate unchanged. Cancellation counts as a failure only when
    /// <typeparamref name="TException"/> is <see cref="OperationCanceledException"/> or one of its base types.
    /// </summary>
    /// <typeparam name="TException">The exception type to handle.</typeparam>
    /// <param name="task">The task.</param>
    /// <param name="handler">Receives the exception.</param>
    /// <returns>A task that completes once the task succeeded or the handler ran.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> or <paramref name="handler"/> is
    /// <c>null</c>.</exception>
    public static Task Catch<TException>(this Task task, Action<TException> handler)
        where TException : Exception
    {
        Check.NotNull(task);
        Check.NotNull(handler);

        return CatchCoreAsync(task, handler);
    }

    /// <summary>
    /// Returns tasks that complete in the order the inputs finish, so results can be processed as they arrive
    /// instead of waiting for the slowest one:
    /// <code>
    /// foreach (Task&lt;Page&gt; next in urls.Select(FetchAsync).InCompletionOrder())
    /// {
    ///     Page page = await next;   // the fastest remaining fetch
    /// }
    /// </code>
    /// Each returned task completes like the input that finished in that position: with its result, its
    /// exception (unwrapped) or its cancellation.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="tasks">The tasks. The sequence is enumerated once, when this method is called.</param>
    /// <returns>As many tasks as <paramref name="tasks"/>, in completion order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tasks"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="tasks"/> contains <c>null</c>.</exception>
    public static IEnumerable<Task<T>> InCompletionOrder<T>(this IEnumerable<Task<T>> tasks)
    {
        Check.NotNull(tasks);

        Task<T>[] inputs = tasks.ToArray();
        if (inputs.Any(task => task is null))
        {
            throw new ArgumentException("The sequence contains a null task.", nameof(tasks));
        }

        TaskCompletionSource<T>[] buckets = inputs
            .Select(_ => new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        int nextBucket = -1;

        foreach (Task<T> input in inputs)
        {
            _ = input.ContinueWith(
                completed => CopyOutcome(completed, buckets[Interlocked.Increment(ref nextBucket)]),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        return buckets.Select(bucket => bucket.Task).ToArray();
    }

    private static void CopyOutcome<T>(Task<T> completed, TaskCompletionSource<T> bucket)
    {
        if (completed.Exception is { } exception)
        {
            bucket.TrySetException(exception.InnerExceptions);
        }
        else if (completed.IsCanceled)
        {
            bucket.TrySetCanceled();
        }
        else
        {
            bucket.TrySetResult(completed.Result);
        }
    }

    private static async Task<TResult> ThenCoreAsync<T, TResult>(Task<T> task, Func<T, TResult> next)
    {
        T result = await task.ConfigureAwait(false);
        return next(result);
    }

    private static async Task<TResult> ThenCoreAsync<T, TResult>(Task<T> task, Func<T, Task<TResult>> next)
    {
        T result = await task.ConfigureAwait(false);
        return await next(result).ConfigureAwait(false);
    }

    private static async Task ThenCoreAsync<T>(Task<T> task, Func<T, Task> next)
    {
        T result = await task.ConfigureAwait(false);
        await next(result).ConfigureAwait(false);
    }

    private static async Task ThenCoreAsync<T>(Task<T> task, Action<T> next)
    {
        T result = await task.ConfigureAwait(false);
        next(result);
    }

    private static async Task<TResult> ThenCoreAsync<TResult>(Task task, Func<TResult> next)
    {
        await task.ConfigureAwait(false);
        return next();
    }

    private static async Task<TResult> ThenCoreAsync<TResult>(Task task, Func<Task<TResult>> next)
    {
        await task.ConfigureAwait(false);
        return await next().ConfigureAwait(false);
    }

    private static async Task ThenCoreAsync(Task task, Func<Task> next)
    {
        await task.ConfigureAwait(false);
        await next().ConfigureAwait(false);
    }

    private static async Task ThenCoreAsync(Task task, Action next)
    {
        await task.ConfigureAwait(false);
        next();
    }

    private static async Task<T> CatchCoreAsync<TException, T>(Task<T> task, Func<TException, T> handler)
        where TException : Exception
    {
        try
        {
            return await task.ConfigureAwait(false);
        }
        catch (TException exception)
        {
            return handler(exception);
        }
    }

    private static async Task CatchCoreAsync<TException>(Task task, Action<TException> handler)
        where TException : Exception
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (TException exception)
        {
            handler(exception);
        }
    }
}
