using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Functions;

public sealed class FunctionAsyncTests
{
    [Fact]
    public async Task SingleFlight_WhenCallsOverlap_ShouldRunTheOperationOnceAndShareTheTask()
    {
        // Arrange
        int runs = 0;
        TaskCompletionSource<int> gate = new TaskCompletionSource<int>();
        Func<Task<int>> load = () =>
        {
            Interlocked.Increment(ref runs);
            return gate.Task;
        };
        Func<Task<int>> loadOnce = load.SingleFlight();

        // Act
        Task<int>[] flights = Enumerable.Range(0, 10).Select(_ => loadOnce()).ToArray();
        gate.SetResult(42);
        int[] results = await Task.WhenAll(flights);

        // Assert
        runs.Should().Be(1);
        flights.Should().AllSatisfy(flight => flight.Should().BeSameAs(flights[0]));
        results.Should().AllBeEquivalentTo(42);
    }

    [Fact]
    public async Task SingleFlight_WhenThePreviousCallCompleted_ShouldStartAFreshRun()
    {
        // Arrange
        int runs = 0;
        Func<Task<int>> load = () => Task.FromResult(Interlocked.Increment(ref runs));
        Func<Task<int>> loadOnce = load.SingleFlight();

        // Act
        Task<int> first = loadOnce();
        int firstResult = await first;
        Task<int> second = loadOnce();
        int secondResult = await second;

        // Assert
        second.Should().NotBeSameAs(first);
        firstResult.Should().Be(1);
        secondResult.Should().Be(2);
    }

    [Fact]
    public async Task SingleFlight_WhenTheOperationFails_ShouldFaultEveryCallerAndNotReuseTheFailure()
    {
        // Arrange
        int runs = 0;
        TaskCompletionSource<int> gate = new TaskCompletionSource<int>();
        Func<Task<int>> load = () =>
        {
            Interlocked.Increment(ref runs);
            return runs == 1 ? gate.Task : Task.FromResult(7);
        };
        Func<Task<int>> loadOnce = load.SingleFlight();

        // Act
        Task<int> first = loadOnce();
        Task<int> alsoFirst = loadOnce();
        gate.SetException(new InvalidOperationException("boom"));
        Func<Task> awaitFirst = async () => await first;
        Func<Task> awaitAlsoFirst = async () => await alsoFirst;
        await awaitFirst.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
        await awaitAlsoFirst.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
        int retried = await loadOnce();

        // Assert
        runs.Should().Be(2);
        retried.Should().Be(7);
    }

    [Fact]
    public async Task SingleFlight_WhenTheOperationThrowsSynchronously_ShouldFaultTheTaskAndRetryNextTime()
    {
        // Arrange
        int runs = 0;
        Func<Task<int>> load = () =>
        {
            runs++;
            if (runs == 1)
            {
                throw new InvalidOperationException("sync");
            }

            return Task.FromResult(runs);
        };
        Func<Task<int>> loadOnce = load.SingleFlight();

        // Act
        Func<Task> act = async () => await loadOnce();
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("sync");
        int second = await loadOnce();

        // Assert
        second.Should().Be(2);
    }

    [Fact]
    public void SingleFlight_WhenOperationIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<Task<int>> operation = null!;

        // Act
        Action act = () => operation.SingleFlight();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("operation");
    }

    [Fact]
    public async Task SingleFlight_Keyed_WhenCallsOverlapForTheSameKey_ShouldShareOneRunPerKey()
    {
        // Arrange
        Dictionary<string, int> runs = new Dictionary<string, int>();
        Dictionary<string, TaskCompletionSource<string>> gates = new Dictionary<string, TaskCompletionSource<string>>
        {
            ["a"] = new TaskCompletionSource<string>(),
            ["b"] = new TaskCompletionSource<string>(),
        };
        Func<string, Task<string>> fetch = key =>
        {
            lock (runs)
            {
                runs[key] = runs.GetOrDefault(key) + 1;
            }

            return gates[key].Task;
        };
        Func<string, Task<string>> fetchOnce = fetch.SingleFlight();

        // Act
        Task<string> firstA = fetchOnce("a");
        Task<string> secondA = fetchOnce("a");
        Task<string> firstB = fetchOnce("b");
        gates["a"].SetResult("A");
        gates["b"].SetResult("B");
        string[] results = await Task.WhenAll(firstA, secondA, firstB);

        // Assert
        secondA.Should().BeSameAs(firstA);
        firstB.Should().NotBeSameAs(firstA);
        runs.Should().Equal(new Dictionary<string, int> { ["a"] = 1, ["b"] = 1 });
        results.Should().Equal("A", "A", "B");
    }

    [Fact]
    public async Task SingleFlight_Keyed_WhenThePreviousCallCompleted_ShouldStartAFreshRunForThatKey()
    {
        // Arrange
        int runs = 0;
        Func<int, Task<int>> fetch = key => Task.FromResult(key + Interlocked.Increment(ref runs));
        Func<int, Task<int>> fetchOnce = fetch.SingleFlight();

        // Act
        int first = await fetchOnce(10);
        int second = await fetchOnce(10);

        // Assert
        first.Should().Be(11);
        second.Should().Be(12);
    }

    [Fact]
    public async Task SingleFlight_Keyed_WhenTheOperationFails_ShouldNotReuseTheFailure()
    {
        // Arrange
        int runs = 0;
        Func<int, Task<int>> fetch = key =>
        {
            runs++;
            return runs == 1 ? Task.FromException<int>(new TimeoutException()) : Task.FromResult(key);
        };
        Func<int, Task<int>> fetchOnce = fetch.SingleFlight();

        // Act
        Func<Task> act = async () => await fetchOnce(5);
        await act.Should().ThrowAsync<TimeoutException>();
        int retried = await fetchOnce(5);

        // Assert
        retried.Should().Be(5);
        runs.Should().Be(2);
    }

    [Fact]
    public void SingleFlight_Keyed_WhenOperationIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, Task<int>> operation = null!;

        // Act
        Action act = () => operation.SingleFlight();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("operation");
    }

    [Fact]
    public async Task Latest_WhenANewCallStarts_ShouldCancelThePreviousCallAndCompleteTheNewOne()
    {
        // Arrange
        List<CancellationToken> tokens = new List<CancellationToken>();
        TaskCompletionSource<string> gate = new TaskCompletionSource<string>();
        Func<string, CancellationToken, Task<string>> search = async (query, token) =>
        {
            tokens.Add(token);
            return await gate.Task.WaitAsync(token);
        };
        Func<string, CancellationToken, Task<string>> searchLatest = search.Latest();

        // Act
        Task<string> first = searchLatest("a", CancellationToken.None);
        Task<string> second = searchLatest("ab", CancellationToken.None);
        bool firstTokenCancelled = tokens[0].IsCancellationRequested;
        gate.SetResult("results");
        Func<Task> awaitFirst = async () => await first;

        // Assert
        firstTokenCancelled.Should().BeTrue();
        tokens[1].IsCancellationRequested.Should().BeFalse();
        await awaitFirst.Should().ThrowAsync<OperationCanceledException>();
        (await second).Should().Be("results");
    }

    [Fact]
    public async Task Latest_WhenTheCallerCancels_ShouldCancelTheOperationToken()
    {
        // Arrange
        using CancellationTokenSource caller = new CancellationTokenSource();
        CancellationToken observed = default;
        Func<string, CancellationToken, Task<int>> search = async (query, token) =>
        {
            observed = token;
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return query.Length;
        };
        Func<string, CancellationToken, Task<int>> searchLatest = search.Latest();

        // Act
        Task<int> call = searchLatest("a", caller.Token);
        caller.Cancel();
        Func<Task> act = async () => await call;

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
        observed.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public async Task Latest_WhenACallCompletes_ShouldDisposeItsLinkedTokenSource()
    {
        // Arrange
        CancellationToken observed = default;
        Func<int, CancellationToken, Task<int>> compute = (value, token) =>
        {
            observed = token;
            return Task.FromResult(value * 2);
        };
        Func<int, CancellationToken, Task<int>> computeLatest = compute.Latest();

        // Act
        int result = await computeLatest(21, CancellationToken.None);
        Action readWaitHandleAfterCompletion = () => _ = observed.WaitHandle;

        // Assert
        result.Should().Be(42);
        observed.IsCancellationRequested.Should().BeFalse();
        readWaitHandleAfterCompletion.Should().Throw<ObjectDisposedException>();
    }

    [Fact]
    public async Task Latest_WhenCallsDoNotOverlap_ShouldNotCancelAnything()
    {
        // Arrange
        Func<int, CancellationToken, Task<int>> compute = (value, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(value + 1);
        };
        Func<int, CancellationToken, Task<int>> computeLatest = compute.Latest();

        // Act
        int first = await computeLatest(1, CancellationToken.None);
        int second = await computeLatest(2, CancellationToken.None);

        // Assert
        first.Should().Be(2);
        second.Should().Be(3);
    }

    [Fact]
    public async Task Latest_WithoutArgument_WhenANewCallStarts_ShouldCancelThePreviousCall()
    {
        // Arrange
        List<CancellationToken> tokens = new List<CancellationToken>();
        TaskCompletionSource<int> gate = new TaskCompletionSource<int>();
        Func<CancellationToken, Task<int>> refresh = async token =>
        {
            tokens.Add(token);
            return await gate.Task.WaitAsync(token);
        };
        Func<CancellationToken, Task<int>> refreshLatest = refresh.Latest();

        // Act
        Task<int> first = refreshLatest(CancellationToken.None);
        Task<int> second = refreshLatest(CancellationToken.None);
        gate.SetResult(1);
        Func<Task> awaitFirst = async () => await first;

        // Assert
        tokens[0].IsCancellationRequested.Should().BeTrue();
        await awaitFirst.Should().ThrowAsync<OperationCanceledException>();
        (await second).Should().Be(1);
    }

    [Fact]
    public void Latest_WhenOperationIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<string, CancellationToken, Task<int>> withArgument = null!;
        Func<CancellationToken, Task<int>> withoutArgument = null!;

        // Act
        Action actWithArgument = () => withArgument.Latest();
        Action actWithoutArgument = () => withoutArgument.Latest();

        // Assert
        actWithArgument.Should().Throw<ArgumentNullException>().WithParameterName("operation");
        actWithoutArgument.Should().Throw<ArgumentNullException>().WithParameterName("operation");
    }
}
