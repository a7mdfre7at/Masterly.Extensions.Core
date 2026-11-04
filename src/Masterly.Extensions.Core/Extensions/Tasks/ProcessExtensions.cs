using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Masterly.Extensions.Core.Internal;

namespace System.Diagnostics;

/// <summary>
/// Makes a <see cref="Process"/> awaitable: <c>int exitCode = await Process.Start("git", "pull");</c>.
/// </summary>
public static class ProcessExtensions
{
    /// <summary>
    /// Awaits the process and returns its exit code.
    /// </summary>
    /// <example><c>int exitCode = await Process.Start("dotnet", "build");</c></example>
    /// <param name="process">The started process. <see cref="Process.Start(string)"/> can return <c>null</c>,
    /// which throws here.</param>
    /// <returns>An awaiter for the exit code.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="process"/> is <c>null</c>.</exception>
    public static TaskAwaiter<int> GetAwaiter(this Process? process)
    {
        return process.WaitForExitCodeAsync(CancellationToken.None).GetAwaiter();
    }

    /// <summary>
    /// Waits for the process to exit and returns its exit code. Cancelling stops the wait, not the process.
    /// On the netstandard2.1 build, asynchronously redirected output (<c>OutputDataReceived</c>) may still be
    /// arriving when this completes; the .NET 10 build waits for it.
    /// </summary>
    /// <param name="process">The started process.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The exit code.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="process"/> is <c>null</c>.</exception>
    /// <exception cref="OperationCanceledException">The wait was cancelled.</exception>
    public static Task<int> WaitForExitCodeAsync(this Process? process, CancellationToken cancellationToken)
    {
        Check.NotNull(process);

        return WaitForExitCodeCoreAsync(process, cancellationToken);
    }

    private static async Task<int> WaitForExitCodeCoreAsync(Process process, CancellationToken cancellationToken)
    {
#if NET5_0_OR_GREATER
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
#else
        TaskCompletionSource<bool> exited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        process.EnableRaisingEvents = true;
        process.Exited += (_, _) => exited.TrySetResult(true);
        if (process.HasExited)
        {
            exited.TrySetResult(true);
        }

        using (cancellationToken.Register(() => exited.TrySetCanceled(cancellationToken)))
        {
            await exited.Task.ConfigureAwait(false);
        }
#endif
        return process.ExitCode;
    }
}
