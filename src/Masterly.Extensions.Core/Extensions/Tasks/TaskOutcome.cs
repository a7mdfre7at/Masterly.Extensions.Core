namespace System.Threading.Tasks;

/// <summary>
/// How one task ended: its result, or the exception that stopped it. Returned by <c>WhenAllSettled()</c>.
/// </summary>
/// <typeparam name="T">The result type.</typeparam>
public sealed class TaskOutcome<T>
{
    private TaskOutcome(T? value, Exception? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>
    /// Gets a value indicating whether the task completed successfully.
    /// </summary>
    public bool IsSuccess => Error is null;

    /// <summary>
    /// Gets the result; <c>default</c> when the task failed.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Gets the exception for a failed task; <c>null</c> on success. A cancelled task reports an
    /// <see cref="OperationCanceledException"/> — often its <see cref="TaskCanceledException"/> subclass, but not
    /// always (an async method that calls <c>ThrowIfCancellationRequested</c> reports the base type), so test for
    /// <c>is OperationCanceledException</c>. A faulted task reports its first exception.
    /// </summary>
    public Exception? Error { get; }

    internal static TaskOutcome<T> Success(T value) => new TaskOutcome<T>(value, null);

    internal static TaskOutcome<T> Failure(Exception error) => new TaskOutcome<T>(default, error);
}
