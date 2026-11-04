using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class RangeExtensionsTests
{
    [Fact]
    public void GetEnumerator_WhenUsedInForeach_ShouldYieldStartUpToExclusiveEnd()
    {
        // Act
        List<int> result = Enumerate(0..3);

        // Assert
        result.Should().Equal(0, 1, 2);
    }

    [Fact]
    public void GetEnumerator_WhenStartIsOmitted_ShouldStartAtZero()
    {
        // Act
        List<int> result = Enumerate(..2);

        // Assert
        result.Should().Equal(0, 1);
    }

    [Fact]
    public void GetEnumerator_WhenStartEqualsEnd_ShouldYieldNothing()
    {
        // Act
        List<int> result = Enumerate(5..5);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetEnumerator_WhenStartIsAfterEnd_ShouldYieldNothing()
    {
        // Act
        List<int> result = Enumerate(5..2);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetEnumerator_WhenStartIsFromEnd_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (^1..).GetEnumerator();

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void GetEnumerator_WhenEndIsFromEnd_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (0..^0).GetEnumerator();

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void GetEnumerator_WhenEndIsOpen_ShouldThrowNotSupportedException()
    {
        // Act
        Action act = () => (3..).GetEnumerator();

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    private static List<int> Enumerate(Range range)
    {
        List<int> numbers = new List<int>();
        foreach (int number in range)
        {
            numbers.Add(number);
        }

        return numbers;
    }
}
