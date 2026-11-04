using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Disposables;

public sealed class DisposableExtensionsTests
{
    [Fact]
    public void AsDisposable_WhenDisposed_ShouldRunTheAction()
    {
        // Arrange
        int runs = 0;
        Action cleanup = () => runs++;
        IDisposable disposable = cleanup.AsDisposable();
        int runsBeforeDispose = runs;

        // Act
        disposable.Dispose();

        // Assert
        runsBeforeDispose.Should().Be(0);
        runs.Should().Be(1);
    }

    [Fact]
    public void AsDisposable_WhenDisposedTwice_ShouldRunTheActionOnce()
    {
        // Arrange
        int runs = 0;
        Action cleanup = () => runs++;
        IDisposable disposable = cleanup.AsDisposable();

        // Act
        disposable.Dispose();
        disposable.Dispose();

        // Assert
        runs.Should().Be(1);
    }

    [Fact]
    public void AsDisposable_WhenUsedInUsingBlock_ShouldRunTheActionAtTheEnd()
    {
        // Arrange
        string title = "before";
        Action restore = () => title = "before";

        // Act
        using (restore.AsDisposable())
        {
            title = "during";
        }

        // Assert
        title.Should().Be("before");
    }

    [Fact]
    public void AsDisposable_WhenDisposedFromManyThreads_ShouldRunTheActionOnce()
    {
        // Arrange
        int runs = 0;
        Action cleanup = () => Interlocked.Increment(ref runs);
        IDisposable disposable = cleanup.AsDisposable();

        // Act
        Parallel.For(0, 200, _ => disposable.Dispose());

        // Assert
        runs.Should().Be(1);
    }

    [Fact]
    public void AsDisposable_WhenActionIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Action onDispose = null!;

        // Act
        Action act = () => onDispose.AsDisposable();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("onDispose");
    }

    [Fact]
    public void DisposeAll_WhenItemsAreValid_ShouldDisposeEachOnce()
    {
        // Arrange
        FakeDisposable first = new FakeDisposable();
        FakeDisposable second = new FakeDisposable();
        List<FakeDisposable> disposables = new List<FakeDisposable> { first, second };

        // Act
        disposables.DisposeAll();

        // Assert
        first.DisposeCount.Should().Be(1);
        second.DisposeCount.Should().Be(1);
    }

    [Fact]
    public void DisposeAll_WhenSequenceContainsNull_ShouldSkipIt()
    {
        // Arrange
        FakeDisposable only = new FakeDisposable();
        IDisposable?[] disposables = { null, only, null };

        // Act
        Action act = () => disposables.DisposeAll();

        // Assert
        act.Should().NotThrow();
        only.DisposeCount.Should().Be(1);
    }

    [Fact]
    public void DisposeAll_WhenSequenceIsEmpty_ShouldDoNothing()
    {
        // Arrange
        IDisposable?[] disposables = Array.Empty<IDisposable?>();

        // Act
        Action act = () => disposables.DisposeAll();

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void DisposeAll_WhenOneItemThrows_ShouldDisposeTheRestAndRethrowThatException()
    {
        // Arrange
        InvalidOperationException failure = new InvalidOperationException("boom");
        FakeDisposable failing = new FakeDisposable(failure);
        FakeDisposable after = new FakeDisposable();
        IDisposable[] disposables = { failing, after };

        // Act
        Action act = () => disposables.DisposeAll();

        // Assert
        act.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(failure);
        after.DisposeCount.Should().Be(1);
    }

    [Fact]
    public void DisposeAll_WhenSeveralItemsThrow_ShouldThrowAggregateExceptionWithEveryFailure()
    {
        // Arrange
        InvalidOperationException firstFailure = new InvalidOperationException("first");
        FormatException secondFailure = new FormatException("second");
        FakeDisposable between = new FakeDisposable();
        IDisposable[] disposables =
        {
            new FakeDisposable(firstFailure),
            between,
            new FakeDisposable(secondFailure),
        };

        // Act
        Action act = () => disposables.DisposeAll();

        // Assert
        act.Should().Throw<AggregateException>()
            .Which.InnerExceptions.Should().Equal(firstFailure, secondFailure);
        between.DisposeCount.Should().Be(1);
    }

    [Fact]
    public void DisposeAll_WhenSequenceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<IDisposable?> disposables = null!;

        // Act
        Action act = () => disposables.DisposeAll();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("disposables");
    }

    private sealed class FakeDisposable : IDisposable
    {
        private readonly Exception? _failure;

        public FakeDisposable(Exception? failure = null)
        {
            _failure = failure;
        }

        public int DisposeCount { get; private set; }

        public void Dispose()
        {
            DisposeCount++;
            if (_failure is not null)
            {
                throw _failure;
            }
        }
    }
}
