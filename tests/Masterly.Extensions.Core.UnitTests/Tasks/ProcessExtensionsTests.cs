using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Tasks;

public sealed class ProcessExtensionsTests
{
    private static readonly TimeSpan GenerousTimeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task GetAwaiter_WhenProcessSucceeds_ShouldReturnZeroExitCode()
    {
        // Arrange
        using Process process = StartDotnet("--version");

        // Act
        int exitCode = await process;

        // Assert
        exitCode.Should().Be(0);
        process.HasExited.Should().BeTrue();
    }

    [Fact]
    public async Task GetAwaiter_WhenProcessFails_ShouldReturnItsNonZeroExitCode()
    {
        // Arrange
        using Process process = StartDotnet("--this-option-does-not-exist");

        // Act
        int exitCode = await process;

        // Assert
        exitCode.Should().NotBe(0);
        exitCode.Should().Be(process.ExitCode);
    }

    [Fact]
    public async Task GetAwaiter_WhenProcessIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Process? process = null;

        // Act
        Func<Task> act = async () => await process;

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("process");
    }

    [Fact]
    public async Task WaitForExitCodeAsync_WhenProcessSucceeds_ShouldReturnZeroExitCode()
    {
        // Arrange
        using Process process = StartDotnet("--version");
        using CancellationTokenSource timeout = new CancellationTokenSource(GenerousTimeout);

        // Act
        int exitCode = await process.WaitForExitCodeAsync(timeout.Token);

        // Assert
        exitCode.Should().Be(0);
    }

    [Fact]
    public async Task WaitForExitCodeAsync_WhenProcessHasAlreadyExited_ShouldReturnTheExitCode()
    {
        // Arrange
        using Process process = StartDotnet("--version");
        process.WaitForExit();

        // Act
        int exitCode = await process.WaitForExitCodeAsync(CancellationToken.None);

        // Assert
        exitCode.Should().Be(0);
    }

    [Fact]
    public void WaitForExitCodeAsync_WhenProcessIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Process? process = null;

        // Act
        Action act = () => process.WaitForExitCodeAsync(CancellationToken.None);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("process");
    }

    [Fact]
    public async Task WaitForExitCodeAsync_WhenTokenIsAlreadyCancelled_ShouldThrowOperationCanceledException()
    {
        // Arrange
        // The process blocks on its redirected standard input, so it is guaranteed to be still running
        // when the wait starts; a short-lived process could exit first and make the test racy.
        using LongRunningProcess running = LongRunningProcess.Start();
        CancellationToken cancelled = new CancellationToken(canceled: true);

        // Act
        Func<Task> act = () => running.Process.WaitForExitCodeAsync(cancelled);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task WaitForExitCodeAsync_WhenCancelledWhileWaiting_ShouldThrowAndLeaveTheProcessRunning()
    {
        // Arrange
        using LongRunningProcess running = LongRunningProcess.Start();
        using CancellationTokenSource cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        // Act
        Func<Task> act = () => running.Process.WaitForExitCodeAsync(cancellation.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
        running.Process.HasExited.Should().BeFalse();
    }

    [Fact]
    public async Task WaitForExitCodeAsync_WhenProcessExitsDuringTheWait_ShouldComplete()
    {
        // Arrange
        using LongRunningProcess running = LongRunningProcess.Start();
        using CancellationTokenSource timeout = new CancellationTokenSource(GenerousTimeout);
        Task<int> wait = running.Process.WaitForExitCodeAsync(timeout.Token);

        // Act
        running.Process.StandardInput.Close();
        int exitCode = await wait;

        // Assert
        exitCode.Should().Be(running.Process.ExitCode);
        running.Process.HasExited.Should().BeTrue();
    }

    private static Process StartDotnet(string arguments)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo("dotnet", arguments)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // '!' is safe: Process.Start only returns null when an existing process is reused (shell execute).
        return Process.Start(startInfo)!;
    }

    /// <summary>
    /// A process that waits on its redirected standard input until it is closed, on every OS.
    /// Disposing kills it if it is still running.
    /// </summary>
    private sealed class LongRunningProcess : IDisposable
    {
        private LongRunningProcess(Process process)
        {
            Process = process;
        }

        public Process Process { get; }

        public static LongRunningProcess Start()
        {
            ProcessStartInfo startInfo = new ProcessStartInfo(OperatingSystem.IsWindows() ? "cmd.exe" : "cat")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            // '!' is safe: Process.Start only returns null when an existing process is reused (shell execute).
            return new LongRunningProcess(Process.Start(startInfo)!);
        }

        public void Dispose()
        {
            Process.Kill();
            Process.WaitForExit();
            Process.Dispose();
        }
    }
}
