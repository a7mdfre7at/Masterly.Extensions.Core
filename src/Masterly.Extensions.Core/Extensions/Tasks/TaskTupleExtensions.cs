using System.Runtime.CompilerServices;
using Masterly.Extensions.Core.Internal;

namespace System.Threading.Tasks;

/// <summary>
/// Lets you await a tuple of tasks. They run concurrently, and the results come back as a tuple:
/// <code>
/// var (user, orders) = await (GetUserAsync(id), GetOrdersAsync(id));
/// </code>
/// It is <see cref="Task.WhenAll(Task[])"/> with typed results. If a task fails, the await throws its exception.
/// </summary>
public static class TaskTupleExtensions
{
    /// <summary>Awaits two tasks concurrently and returns both results.</summary>
    /// <typeparam name="T1">The first result type.</typeparam>
    /// <typeparam name="T2">The second result type.</typeparam>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter for the combined results.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter<(T1, T2)> GetAwaiter<T1, T2>(this (Task<T1>, Task<T2>) tasks)
    {
        return CombineAsync(tasks).GetAwaiter();
    }

    /// <summary>Awaits three tasks concurrently and returns all results.</summary>
    /// <typeparam name="T1">The first result type.</typeparam>
    /// <typeparam name="T2">The second result type.</typeparam>
    /// <typeparam name="T3">The third result type.</typeparam>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter for the combined results.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter<(T1, T2, T3)> GetAwaiter<T1, T2, T3>(this (Task<T1>, Task<T2>, Task<T3>) tasks)
    {
        return CombineAsync(tasks).GetAwaiter();
    }

    /// <summary>Awaits four tasks concurrently and returns all results.</summary>
    /// <typeparam name="T1">The first result type.</typeparam>
    /// <typeparam name="T2">The second result type.</typeparam>
    /// <typeparam name="T3">The third result type.</typeparam>
    /// <typeparam name="T4">The fourth result type.</typeparam>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter for the combined results.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter<(T1, T2, T3, T4)> GetAwaiter<T1, T2, T3, T4>(
        this (Task<T1>, Task<T2>, Task<T3>, Task<T4>) tasks)
    {
        return CombineAsync(tasks).GetAwaiter();
    }

    /// <summary>Awaits five tasks concurrently and returns all results.</summary>
    /// <typeparam name="T1">The first result type.</typeparam>
    /// <typeparam name="T2">The second result type.</typeparam>
    /// <typeparam name="T3">The third result type.</typeparam>
    /// <typeparam name="T4">The fourth result type.</typeparam>
    /// <typeparam name="T5">The fifth result type.</typeparam>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter for the combined results.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter<(T1, T2, T3, T4, T5)> GetAwaiter<T1, T2, T3, T4, T5>(
        this (Task<T1>, Task<T2>, Task<T3>, Task<T4>, Task<T5>) tasks)
    {
        return CombineAsync(tasks).GetAwaiter();
    }

    /// <summary>Awaits two tasks without results concurrently.</summary>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter that completes when both tasks complete.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter GetAwaiter(this (Task, Task) tasks)
    {
        return WhenAll(tasks.Item1, tasks.Item2).GetAwaiter();
    }

    /// <summary>Awaits three tasks without results concurrently.</summary>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter that completes when all tasks complete.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter GetAwaiter(this (Task, Task, Task) tasks)
    {
        return WhenAll(tasks.Item1, tasks.Item2, tasks.Item3).GetAwaiter();
    }

    /// <summary>Awaits four tasks without results concurrently.</summary>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter that completes when all tasks complete.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter GetAwaiter(this (Task, Task, Task, Task) tasks)
    {
        return WhenAll(tasks.Item1, tasks.Item2, tasks.Item3, tasks.Item4).GetAwaiter();
    }

    /// <summary>Awaits five tasks without results concurrently.</summary>
    /// <param name="tasks">The tasks.</param>
    /// <returns>An awaiter that completes when all tasks complete.</returns>
    /// <exception cref="ArgumentNullException">A task is <c>null</c>.</exception>
    public static TaskAwaiter GetAwaiter(this (Task, Task, Task, Task, Task) tasks)
    {
        return WhenAll(tasks.Item1, tasks.Item2, tasks.Item3, tasks.Item4, tasks.Item5).GetAwaiter();
    }

    private static Task WhenAll(params Task[] tasks)
    {
        foreach (Task task in tasks)
        {
            Check.NotNull(task, nameof(tasks));
        }

        return Task.WhenAll(tasks);
    }

    private static async Task<(T1, T2)> CombineAsync<T1, T2>((Task<T1>, Task<T2>) tasks)
    {
        await WhenAll(tasks.Item1, tasks.Item2).ConfigureAwait(false);
        return (await tasks.Item1.ConfigureAwait(false), await tasks.Item2.ConfigureAwait(false));
    }

    private static async Task<(T1, T2, T3)> CombineAsync<T1, T2, T3>((Task<T1>, Task<T2>, Task<T3>) tasks)
    {
        await WhenAll(tasks.Item1, tasks.Item2, tasks.Item3).ConfigureAwait(false);
        return (
            await tasks.Item1.ConfigureAwait(false),
            await tasks.Item2.ConfigureAwait(false),
            await tasks.Item3.ConfigureAwait(false));
    }

    private static async Task<(T1, T2, T3, T4)> CombineAsync<T1, T2, T3, T4>(
        (Task<T1>, Task<T2>, Task<T3>, Task<T4>) tasks)
    {
        await WhenAll(tasks.Item1, tasks.Item2, tasks.Item3, tasks.Item4).ConfigureAwait(false);
        return (
            await tasks.Item1.ConfigureAwait(false),
            await tasks.Item2.ConfigureAwait(false),
            await tasks.Item3.ConfigureAwait(false),
            await tasks.Item4.ConfigureAwait(false));
    }

    private static async Task<(T1, T2, T3, T4, T5)> CombineAsync<T1, T2, T3, T4, T5>(
        (Task<T1>, Task<T2>, Task<T3>, Task<T4>, Task<T5>) tasks)
    {
        await WhenAll(tasks.Item1, tasks.Item2, tasks.Item3, tasks.Item4, tasks.Item5).ConfigureAwait(false);
        return (
            await tasks.Item1.ConfigureAwait(false),
            await tasks.Item2.ConfigureAwait(false),
            await tasks.Item3.ConfigureAwait(false),
            await tasks.Item4.ConfigureAwait(false),
            await tasks.Item5.ConfigureAwait(false));
    }
}
