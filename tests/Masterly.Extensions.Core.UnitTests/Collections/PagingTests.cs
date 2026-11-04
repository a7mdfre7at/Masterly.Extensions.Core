using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class PagingTests
{
    [Fact]
    public void ToPage_WhenFirstPageIsRequested_ShouldReturnItsItemsAndTotals()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 25);

        // Act
        Page<int> page = source.ToPage(pageNumber: 1, pageSize: 10);

        // Assert
        page.Items.Should().Equal(1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
        page.PageNumber.Should().Be(1);
        page.PageSize.Should().Be(10);
        page.TotalCount.Should().Be(25);
        page.TotalPages.Should().Be(3);
        page.HasPrevious.Should().BeFalse();
        page.HasNext.Should().BeTrue();
    }

    [Fact]
    public void ToPage_WhenMiddlePageIsRequested_ShouldHavePreviousAndNext()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 25);

        // Act
        Page<int> page = source.ToPage(pageNumber: 2, pageSize: 10);

        // Assert
        page.Items.Should().Equal(11, 12, 13, 14, 15, 16, 17, 18, 19, 20);
        page.HasPrevious.Should().BeTrue();
        page.HasNext.Should().BeTrue();
    }

    [Fact]
    public void ToPage_WhenLastPageIsPartial_ShouldReturnTheRemainingItems()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 25);

        // Act
        Page<int> page = source.ToPage(pageNumber: 3, pageSize: 10);

        // Assert
        page.Items.Should().Equal(21, 22, 23, 24, 25);
        page.HasPrevious.Should().BeTrue();
        page.HasNext.Should().BeFalse();
    }

    [Fact]
    public void ToPage_WhenPageIsPastTheEnd_ShouldReturnNoItemsButKeepTheTotals()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 25);

        // Act
        Page<int> page = source.ToPage(pageNumber: 5, pageSize: 10);

        // Assert
        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(25);
        page.TotalPages.Should().Be(3);
        page.HasPrevious.Should().BeTrue();
        page.HasNext.Should().BeFalse();
    }

    [Fact]
    public void ToPage_WhenCountIsAnExactMultipleOfThePageSize_ShouldNotAddAnEmptyPage()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 20);

        // Act
        Page<int> page = source.ToPage(pageNumber: 2, pageSize: 10);

        // Assert
        page.TotalPages.Should().Be(2);
        page.Items.Should().HaveCount(10);
        page.HasNext.Should().BeFalse();
    }

    [Fact]
    public void ToPage_WhenSourceIsEmpty_ShouldHaveZeroPagesAndNoNavigation()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Empty<int>();

        // Act
        Page<int> page = source.ToPage(pageNumber: 1, pageSize: 10);

        // Assert
        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(0);
        page.TotalPages.Should().Be(0);
        page.HasPrevious.Should().BeFalse();
        page.HasNext.Should().BeFalse();
    }

    [Fact]
    public void ToPage_WhenSourceIsALazySequence_ShouldCountEveryItem()
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 7).Where(number => number > 0);

        // Act
        Page<int> page = source.ToPage(pageNumber: 2, pageSize: 3);

        // Assert
        page.Items.Should().Equal(4, 5, 6);
        page.TotalCount.Should().Be(7);
        page.TotalPages.Should().Be(3);
    }

    [Theory]
    [InlineData(0, 10, "pageNumber")]
    [InlineData(-1, 10, "pageNumber")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, -5, "pageSize")]
    public void ToPage_WhenPageNumberOrSizeIsBelowOne_ShouldThrowArgumentOutOfRangeException(
        int pageNumber,
        int pageSize,
        string parameterName)
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 5);

        // Act
        Action act = () => source.ToPage(pageNumber, pageSize);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(parameterName);
    }

    [Fact]
    public void ToPage_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.ToPage(1, 10);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void ToPageQueryable_WhenSourceIsAQuery_ShouldCountAndPageThroughTheQueryProvider()
    {
        // Arrange
        TrackingQueryable<int> source = new TrackingQueryable<int>(Enumerable.Range(1, 25).AsQueryable());

        // Act
        Page<int> page = source.ToPage(pageNumber: 3, pageSize: 10);

        // Assert
        page.Items.Should().Equal(21, 22, 23, 24, 25);
        page.TotalCount.Should().Be(25);
        page.TotalPages.Should().Be(3);
        source.ExecutedMethods.Should().Equal("Count");
        source.EnumeratedMethods.Should().Equal("Take");
    }

    [Fact]
    public void ToPageQueryable_WhenPageIsPastTheEnd_ShouldReturnNoItems()
    {
        // Arrange
        IQueryable<int> source = Enumerable.Range(1, 5).AsQueryable();

        // Act
        Page<int> page = source.ToPage(pageNumber: 4, pageSize: 2);

        // Assert
        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(5);
        page.TotalPages.Should().Be(3);
        page.HasPrevious.Should().BeTrue();
        page.HasNext.Should().BeFalse();
    }

    [Fact]
    public void ToPageQueryable_WhenQueryIsEmpty_ShouldHaveZeroPages()
    {
        // Arrange
        IQueryable<int> source = Array.Empty<int>().AsQueryable();

        // Act
        Page<int> page = source.ToPage(pageNumber: 1, pageSize: 10);

        // Assert
        page.TotalPages.Should().Be(0);
        page.HasPrevious.Should().BeFalse();
        page.HasNext.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, 10, "pageNumber")]
    [InlineData(1, 0, "pageSize")]
    public void ToPageQueryable_WhenPageNumberOrSizeIsBelowOne_ShouldThrowArgumentOutOfRangeException(
        int pageNumber,
        int pageSize,
        string parameterName)
    {
        // Arrange
        IQueryable<int> source = Enumerable.Range(1, 5).AsQueryable();

        // Act
        Action act = () => source.ToPage(pageNumber, pageSize);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(parameterName);
    }

    [Fact]
    public void ToPageQueryable_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IQueryable<int> source = null!;

        // Act
        Action act = () => source.ToPage(1, 10);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Theory]
    [InlineData(int.MaxValue, 2)]
    [InlineData(1073741825, 4)]
    [InlineData(3, int.MaxValue)]
    [InlineData(21474838, 100)]
    public void ToPage_WhenOffsetOverflowsAnInt_ShouldReturnNoItemsButKeepTheTotals(int pageNumber, int pageSize)
    {
        // Arrange
        IEnumerable<int> source = Enumerable.Range(1, 10).ToArray();

        // Act
        Page<int> page = source.ToPage(pageNumber, pageSize);

        // Assert
        page.Items.Should().BeEmpty();
        page.PageNumber.Should().Be(pageNumber);
        page.TotalCount.Should().Be(10);
        page.HasNext.Should().BeFalse();
    }

    [Theory]
    [InlineData(int.MaxValue, 2)]
    [InlineData(1073741825, 4)]
    [InlineData(3, int.MaxValue)]
    public void ToPageQueryable_WhenOffsetOverflowsAnInt_ShouldReturnNoItemsAndRunOnlyTheCount(
        int pageNumber,
        int pageSize)
    {
        // Arrange
        TrackingQueryable<int> source = new TrackingQueryable<int>(Enumerable.Range(1, 10).AsQueryable());

        // Act
        Page<int> page = source.ToPage(pageNumber, pageSize);

        // Assert
        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(10);
        source.ExecutedMethods.Should().Equal("Count");
        source.EnumeratedMethods.Should().BeEmpty();
    }

    [Fact]
    public void ToPageQueryable_WhenPageIsPastTheEnd_ShouldRunOnlyTheCount()
    {
        // Arrange
        TrackingQueryable<int> source = new TrackingQueryable<int>(Enumerable.Range(1, 5).AsQueryable());

        // Act
        Page<int> page = source.ToPage(pageNumber: 4, pageSize: 2);

        // Assert
        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(5);
        source.ExecutedMethods.Should().Equal("Count");
        source.EnumeratedMethods.Should().BeEmpty();
    }

    [Fact]
    public void PageConstructor_WhenItemsIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => _ = new Page<int>(null!, 1, 10, 0);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("items");
    }

    private static string MethodName(Expression expression)
    {
        return expression is MethodCallExpression call ? call.Method.Name : expression.NodeType.ToString();
    }

    /// <summary>
    /// Records which LINQ operators reach the query provider, to prove that the IQueryable overload runs Count and
    /// Skip/Take as queries instead of loading every row.
    /// </summary>
    private sealed class QueryLog
    {
        public List<string> Executed { get; } = new List<string>();

        public List<string> Enumerated { get; } = new List<string>();
    }

    private sealed class TrackingQueryable<T> : IQueryable<T>
    {
        private readonly IQueryable<T> _inner;
        private readonly TrackingProvider _provider;

        public TrackingQueryable(IQueryable<T> inner)
            : this(inner, new TrackingProvider(inner.Provider, new QueryLog()))
        {
        }

        public TrackingQueryable(IQueryable<T> inner, TrackingProvider provider)
        {
            _inner = inner;
            _provider = provider;
        }

        public Type ElementType => typeof(T);

        public Expression Expression => _inner.Expression;

        public IQueryProvider Provider => _provider;

        public List<string> ExecutedMethods => _provider.Log.Executed;

        public List<string> EnumeratedMethods => _provider.Log.Enumerated;

        public IEnumerator<T> GetEnumerator()
        {
            _provider.Log.Enumerated.Add(MethodName(_inner.Expression));
            return _inner.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    private sealed class TrackingProvider : IQueryProvider
    {
        private readonly IQueryProvider _inner;

        public TrackingProvider(IQueryProvider inner, QueryLog log)
        {
            _inner = inner;
            Log = log;
        }

        public QueryLog Log { get; }

        public IQueryable CreateQuery(Expression expression)
        {
            throw new NotSupportedException("Queryable operators call the generic CreateQuery.");
        }

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
        {
            return new TrackingQueryable<TElement>(_inner.CreateQuery<TElement>(expression), this);
        }

        public object? Execute(Expression expression)
        {
            Log.Executed.Add(MethodName(expression));
            return _inner.Execute(expression);
        }

        public TResult Execute<TResult>(Expression expression)
        {
            Log.Executed.Add(MethodName(expression));
            return _inner.Execute<TResult>(expression);
        }
    }
}
