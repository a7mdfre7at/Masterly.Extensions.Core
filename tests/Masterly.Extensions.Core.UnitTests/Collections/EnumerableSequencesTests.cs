using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class EnumerableSequencesTests
{
    [Fact]
    public void Scan_WhenSumming_ShouldYieldRunningTotals()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2, 3, 4 }.Scan((sum, item) => sum + item);

        // Assert
        result.ShouldBe(new[] { 1, 3, 6, 10 });
    }

    [Fact]
    public void Scan_WhenSequenceHasOneItem_ShouldYieldThatItem()
    {
        // Act
        IEnumerable<int> result = new[] { 7 }.Scan((sum, item) => sum + item);

        // Assert
        result.ShouldBe(new[] { 7 });
    }

    [Fact]
    public void Scan_WhenSequenceIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = Array.Empty<int>().Scan((sum, item) => sum + item);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void Scan_WhenTrackingRunningMaximum_ShouldYieldMaximumSoFar()
    {
        // Act
        IEnumerable<int> result = new[] { 3, 1, 4, 1, 5 }.Scan(Math.Max);

        // Assert
        result.ShouldBe(new[] { 3, 3, 4, 4, 5 });
    }

    [Fact]
    public void Scan_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Scan((sum, item) => sum + item);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void Scan_WhenAccumulatorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int, int> accumulator = null!;

        // Act
        Action act = () => new[] { 1 }.Scan(accumulator);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("accumulator");
    }

    [Fact]
    public void ScanWithSeed_WhenSumming_ShouldYieldOneValuePerItemExcludingTheSeed()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 2, 3 }.Scan(10, (sum, item) => sum + item);

        // Assert
        result.ShouldBe(new[] { 11, 13, 16 });
    }

    [Fact]
    public void ScanWithSeed_WhenAccumulatedTypeDiffers_ShouldYieldAccumulatedValues()
    {
        // Act
        IEnumerable<string> result = new[] { 'a', 'b', 'c' }.Scan(string.Empty, (text, letter) => $"{text}{letter}");

        // Assert
        result.ShouldBe(new[] { "a", "ab", "abc" });
    }

    [Fact]
    public void ScanWithSeed_WhenSequenceIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<decimal> result = Array.Empty<decimal>().Scan(100m, (balance, amount) => balance + amount);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void ScanWithSeed_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Scan(0, (sum, item) => sum + item);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void ScanWithSeed_WhenAccumulatorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<long, int, long> accumulator = null!;

        // Act
        Action act = () => new[] { 1 }.Scan(0L, accumulator);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("accumulator");
    }

    [Fact]
    public void Window_WhenSizeIsThreeOverFiveItems_ShouldYieldThreeWindows()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2, 3, 4, 5 }.Window(3).ToList();

        // Assert
        result.Count().ShouldBe(3);
        result[0].ShouldBe(new[] { 1, 2, 3 });
        result[1].ShouldBe(new[] { 2, 3, 4 });
        result[2].ShouldBe(new[] { 3, 4, 5 });
    }

    [Fact]
    public void Window_WhenSizeIsOne_ShouldYieldEachItemAlone()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2 }.Window(1).ToList();

        // Assert
        result.Count().ShouldBe(2);
        result[0].ShouldBe(new[] { 1 });
        result[1].ShouldBe(new[] { 2 });
    }

    [Fact]
    public void Window_WhenSizeEqualsCount_ShouldYieldOneWindow()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2, 3 }.Window(3).ToList();

        // Assert
        result.ShouldHaveSingleItem().ShouldBe(new[] { 1, 2, 3 });
    }

    [Fact]
    public void Window_WhenSizeIsLargerThanCount_ShouldYieldNothing()
    {
        // Act
        IEnumerable<IReadOnlyList<int>> result = new[] { 1, 2 }.Window(3);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void Window_WhenWindowsAreKept_ShouldBeIndependentCopies()
    {
        // Act
        List<IReadOnlyList<int>> result = new[] { 1, 2, 3, 4 }.Window(2).ToList();

        // Assert
        result[0].ShouldNotBeSameAs(result[1]);
        result[0].ShouldBe(new[] { 1, 2 });
        result[1].ShouldBe(new[] { 2, 3 });
        result[2].ShouldBe(new[] { 3, 4 });
    }

    [Fact]
    public void Window_WhenComputingMovingAverage_ShouldAverageEachWindow()
    {
        // Act
        IEnumerable<double> result = new[] { 2.0, 4.0, 6.0, 8.0 }.Window(2).Select(window => window.Average());

        // Assert
        result.ShouldBe(new[] { 3.0, 5.0, 7.0 });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Window_WhenSizeIsBelowOne_ShouldThrowArgumentOutOfRangeException(int size)
    {
        // Act
        Action act = () => new[] { 1, 2 }.Window(size);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("size");
    }

    [Fact]
    public void Window_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.Window(2);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void DistinctUntilChanged_WhenConsecutiveDuplicates_ShouldDropThem()
    {
        // Act
        IEnumerable<int> result = new[] { 1, 1, 2, 2, 2, 1 }.DistinctUntilChanged();

        // Assert
        result.ShouldBe(new[] { 1, 2, 1 });
    }

    [Fact]
    public void DistinctUntilChanged_WhenSequenceIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<int> result = Array.Empty<int>().DistinctUntilChanged();

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void DistinctUntilChanged_WhenSequenceContainsNulls_ShouldTreatNullsAsEqualToEachOther()
    {
        // Act
        IEnumerable<string?> result = new[] { null, null, "a", null, null, "b" }.DistinctUntilChanged();

        // Assert
        result.ShouldBe(new[] { null, "a", null, "b" });
    }

    [Fact]
    public void DistinctUntilChanged_WhenFirstItemEqualsTheDefaultValue_ShouldStillYieldIt()
    {
        // Act
        IEnumerable<int> result = new[] { 0, 0, 1 }.DistinctUntilChanged();

        // Assert
        result.ShouldBe(new[] { 0, 1 });
    }

    [Fact]
    public void DistinctUntilChanged_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.DistinctUntilChanged();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void DistinctUntilChangedByKey_WhenKeyRepeats_ShouldKeepOnlyTheFirstItemOfEachRun()
    {
        // Arrange
        (int Id, string Status)[] events = { (1, "Open"), (2, "Open"), (3, "Closed"), (4, "Open") };

        // Act
        IEnumerable<int> result = events.DistinctUntilChanged(item => item.Status).Select(item => item.Id);

        // Assert
        result.ShouldBe(new[] { 1, 3, 4 });
    }

    [Fact]
    public void DistinctUntilChangedByKey_WhenComparerIgnoresCase_ShouldTreatCaseVariantsAsEqual()
    {
        // Act
        IEnumerable<string> result = new[] { "a", "A", "b", "B", "a" }
            .DistinctUntilChanged(item => item, StringComparer.OrdinalIgnoreCase);

        // Assert
        result.ShouldBe(new[] { "a", "b", "a" });
    }

    [Fact]
    public void DistinctUntilChangedByKey_WhenComparerIsNull_ShouldUseDefaultEquality()
    {
        // Act
        IEnumerable<string> result = new[] { "a", "A", "A" }.DistinctUntilChanged(item => item, comparer: null);

        // Assert
        result.ShouldBe(new[] { "a", "A" });
    }

    [Fact]
    public void DistinctUntilChangedByKey_WhenKeysAreNull_ShouldCompareThemSafely()
    {
        // Arrange
        string?[] source = { "x", null, null, "y" };

        // Act
        IEnumerable<string?> result = source.DistinctUntilChanged(item => item, StringComparer.OrdinalIgnoreCase);

        // Assert
        result.ShouldBe(new[] { "x", null, "y" });
    }

    [Fact]
    public void DistinctUntilChangedByKey_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<string> source = null!;

        // Act
        Action act = () => source.DistinctUntilChanged(item => item.Length);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void DistinctUntilChangedByKey_WhenKeySelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<string, int> keySelector = null!;

        // Act
        Action act = () => new[] { "a" }.DistinctUntilChanged(keySelector);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("keySelector");
    }

    [Fact]
    public void CartesianProduct_WhenBothSequencesHaveItems_ShouldPairEveryItemInOrder()
    {
        // Act
        IEnumerable<(int First, string Second)> result = new[] { 1, 2 }.CartesianProduct(new[] { "a", "b" });

        // Assert
        result.ShouldBe(new[] { (1, "a"), (1, "b"), (2, "a"), (2, "b") });
    }

    [Fact]
    public void CartesianProduct_WhenSourceIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<(int First, string Second)> result = Array.Empty<int>().CartesianProduct(new[] { "a" });

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void CartesianProduct_WhenOtherIsEmpty_ShouldYieldNothing()
    {
        // Act
        IEnumerable<(int First, string Second)> result = new[] { 1, 2 }.CartesianProduct(Array.Empty<string>());

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void CartesianProduct_WhenOtherIsEnumerated_ShouldEnumerateItOnce()
    {
        // Arrange
        CountingSequence<string> other = new CountingSequence<string>("a", "b");

        // Act
        List<(int First, string Second)> result = new[] { 1, 2, 3 }.CartesianProduct(other).ToList();

        // Assert
        result.Count().ShouldBe(6);
        other.EnumerationCount.ShouldBe(1);
    }

    [Fact]
    public void CartesianProduct_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.CartesianProduct(new[] { "a" });

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void CartesianProduct_WhenOtherIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<string> other = null!;

        // Act
        Action act = () => new[] { 1 }.CartesianProduct(other);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("other");
    }

    [Fact]
    public void CartesianProductWithSelector_WhenCombining_ShouldYieldOneResultPerPairInOrder()
    {
        // Act
        IEnumerable<string> result = new[] { "S", "M" }.CartesianProduct(
            new[] { "Red", "Blue" },
            (size, color) => $"{size}-{color}");

        // Assert
        result.ShouldBe(new[] { "S-Red", "S-Blue", "M-Red", "M-Blue" });
    }

    [Fact]
    public void CartesianProductWithSelector_WhenOtherIsEnumerated_ShouldEnumerateItOnce()
    {
        // Arrange
        CountingSequence<int> other = new CountingSequence<int>(10, 20);

        // Act
        List<int> result = new[] { 1, 2, 3 }.CartesianProduct(other, (first, second) => first + second).ToList();

        // Assert
        result.ShouldBe(new[] { 11, 21, 12, 22, 13, 23 });
        other.EnumerationCount.ShouldBe(1);
    }

    [Fact]
    public void CartesianProductWithSelector_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> source = null!;

        // Act
        Action act = () => source.CartesianProduct(new[] { 1 }, (first, second) => first + second);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void CartesianProductWithSelector_WhenOtherIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<int> other = null!;

        // Act
        Action act = () => new[] { 1 }.CartesianProduct(other, (first, second) => first + second);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("other");
    }

    [Fact]
    public void CartesianProductWithSelector_WhenSelectorIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int, int> resultSelector = null!;

        // Act
        Action act = () => new[] { 1 }.CartesianProduct(new[] { 2 }, resultSelector);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("resultSelector");
    }

    [Fact]
    public void ToCsv_WhenItemsHaveSimpleValues_ShouldWriteHeaderAndOneRowPerItemWithCrlf()
    {
        // Arrange
        CsvPerson[] people = { new CsvPerson("Ann", 30), new CsvPerson("Bob", 41) };

        // Act
        string result = people.ToCsv();

        // Assert
        result.ShouldBe("Name,Age\r\nAnn,30\r\nBob,41\r\n");
    }

    [Fact]
    public void ToCsv_WhenSourceIsEmpty_ShouldWriteOnlyTheHeader()
    {
        // Act
        string result = Array.Empty<CsvPerson>().ToCsv();

        // Assert
        result.ShouldBe("Name,Age\r\n");
    }

    [Theory]
    [InlineData("Smith, John", "\"Smith, John\"")]
    [InlineData("He said \"hi\"", "\"He said \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("line1\r\nline2", "\"line1\r\nline2\"")]
    [InlineData("plain", "plain")]
    public void ToCsv_WhenFieldNeedsQuoting_ShouldQuoteItPerRfc4180(string name, string expectedField)
    {
        // Arrange
        CsvPerson[] people = { new CsvPerson(name, 1) };

        // Act
        string result = people.ToCsv();

        // Assert
        result.ShouldBe($"Name,Age\r\n{expectedField},1\r\n");
    }

    [Fact]
    public void ToCsv_WhenSeparatorIsSemicolon_ShouldSeparateAndQuoteBySemicolon()
    {
        // Arrange
        CsvPerson[] people = { new CsvPerson("a;b", 1), new CsvPerson("c,d", 2) };

        // Act
        string result = people.ToCsv(';');

        // Assert
        result.ShouldBe("Name;Age\r\n\"a;b\";1\r\nc,d;2\r\n");
    }

    [Fact]
    public void ToCsv_WhenCurrentCultureUsesDecimalComma_ShouldStillUseInvariantCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");
        CsvMeasurement[] rows = { new CsvMeasurement(1234.5m, 0.25, new DateTime(2024, 5, 17, 10, 30, 0)) };

        // Act
        string result = rows.ToCsv();

        // Assert
        result.ShouldBe("Price,Ratio,TakenAt\r\n1234.5,0.25,2024-05-17T10:30:00.0000000\r\n");
    }

    [Fact]
    public void ToCsv_WhenDateIsUtc_ShouldWriteIso8601WithZone()
    {
        // Arrange
        CsvMeasurement[] rows = { new CsvMeasurement(1m, 1, new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc)) };

        // Act
        string result = rows.ToCsv();

        // Assert
        result.ShouldEndWith(",2024-01-02T03:04:05.0000000Z\r\n", Case.Sensitive);
    }

    [Fact]
    public void ToCsv_WhenValueIsNull_ShouldWriteEmptyField()
    {
        // Arrange
        CsvPerson[] people = { new CsvPerson(null, 5) };

        // Act
        string result = people.ToCsv();

        // Assert
        result.ShouldBe("Name,Age\r\n,5\r\n");
    }

    [Theory]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("+1", "'+1")]
    [InlineData("-5", "'-5")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("\tx", "'\tx")]
    [InlineData("\rx", "\"'\rx\"")]
    [InlineData("=1,2", "\"'=1,2\"")]
    [InlineData("a=b", "a=b")]
    public void ToCsv_WhenTextStartsWithFormulaCharacter_ShouldPrefixApostrophe(string name, string expectedField)
    {
        // Arrange
        CsvPerson[] people = { new CsvPerson(name, 1) };

        // Act
        string result = people.ToCsv();

        // Assert
        result.ShouldBe($"Name,Age\r\n{expectedField},1\r\n");
    }

    [Fact]
    public void ToCsv_WhenNumberIsNegative_ShouldNotTreatItAsAFormula()
    {
        // Arrange
        CsvMeasurement[] rows = { new CsvMeasurement(-3m, -0.5, new DateTime(2024, 1, 1)) };

        // Act
        string result = rows.ToCsv();

        // Assert
        result.ShouldBe("Price,Ratio,TakenAt\r\n-3,-0.5,2024-01-01T00:00:00.0000000\r\n");
    }

    [Fact]
    public void ToCsv_WhenFormulaProtectionIsOff_ShouldLeaveTextUnchanged()
    {
        // Arrange
        CsvPerson[] people = { new CsvPerson("=SUM(A1)", 1) };

        // Act
        string result = people.ToCsv(protectFormulas: false);

        // Assert
        result.ShouldBe("Name,Age\r\n=SUM(A1),1\r\n");
    }

    [Fact]
    public void ToCsv_WhenValueIsBoolean_ShouldWriteLowerCase()
    {
        // Arrange
        CsvFlag[] rows = { new CsvFlag(true), new CsvFlag(false) };

        // Act
        string result = rows.ToCsv();

        // Assert
        result.ShouldBe("IsActive\r\ntrue\r\nfalse\r\n");
    }

    [Fact]
    public void ToCsv_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<CsvPerson> source = null!;

        // Act
        Action act = () => source.ToCsv();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void Iterate_WhenDoublingFromOne_ShouldYieldPowersOfTwo()
    {
        // Act
        IEnumerable<int> result = 1.Iterate(number => number * 2).Take(5);

        // Assert
        result.ShouldBe(new[] { 1, 2, 4, 8, 16 });
    }

    [Fact]
    public void Iterate_WhenTakingOne_ShouldYieldOnlyTheSeedWithoutCallingNext()
    {
        // Arrange
        int calls = 0;
        Func<int, int> next = number =>
        {
            calls++;
            return number + 1;
        };

        // Act
        List<int> result = 10.Iterate(next).Take(1).ToList();

        // Assert
        result.ShouldBe(new[] { 10 });
        calls.ShouldBe(0);
    }

    [Fact]
    public void Iterate_WhenCombinedWithTakeWhile_ShouldStopAtTheCondition()
    {
        // Act
        IEnumerable<int> result = 1.Iterate(number => number * 3).TakeWhile(number => number < 100);

        // Assert
        result.ShouldBe(new[] { 1, 3, 9, 27, 81 });
    }

    [Fact]
    public void Iterate_WhenWalkingMonths_ShouldYieldEveryMonthUpToTheEnd()
    {
        // Arrange
        DateTime start = new DateTime(2024, 1, 31);
        DateTime end = new DateTime(2024, 5, 1);

        // Act
        IEnumerable<DateTime> result = start.Iterate(date => date.AddMonths(1)).TakeWhile(date => date <= end);

        // Assert
        result.ShouldBe(new[] { new DateTime(2024, 1, 31),
            new DateTime(2024, 2, 29),
            new DateTime(2024, 3, 29),
            new DateTime(2024, 4, 29) });
    }

    [Fact]
    public void Iterate_WhenNotEnumerated_ShouldNotCallNext()
    {
        // Arrange
        int calls = 0;
        Func<int, int> next = number =>
        {
            calls++;
            return number;
        };

        // Act
        IEnumerable<int> result = 0.Iterate(next);

        // Assert
        result.ShouldNotBeNull();
        calls.ShouldBe(0);
    }

    [Fact]
    public void Iterate_WhenTakingFive_ShouldCallNextFourTimes()
    {
        // Arrange
        int calls = 0;
        Func<int, int> next = number =>
        {
            calls++;
            return number + 1;
        };

        // Act
        List<int> result = 0.Iterate(next).Take(5).ToList();

        // Assert
        result.ShouldBe(new[] { 0, 1, 2, 3, 4 });
        calls.ShouldBe(4);
    }

    [Fact]
    public void Iterate_WhenSeedIsAReference_ShouldAllowNullValues()
    {
        // Act
        IEnumerable<string?> result = "a".Iterate<string?>(_ => null).Take(3);

        // Assert
        result.ShouldBe(new[] { "a", null, null });
    }

    [Fact]
    public void Iterate_WhenNextIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Func<int, int> next = null!;

        // Act
        Action act = () => 1.Iterate(next);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("next");
    }

    private sealed record CsvPerson(string? Name, int Age);

    private sealed record CsvMeasurement(decimal Price, double Ratio, DateTime TakenAt);

    private sealed record CsvFlag(bool IsActive);

    /// <summary>
    /// A sequence that counts how many times it has been enumerated.
    /// </summary>
    private sealed class CountingSequence<T> : IEnumerable<T>
    {
        private readonly T[] _items;

        public CountingSequence(params T[] items)
        {
            _items = items;
        }

        public int EnumerationCount { get; private set; }

        public IEnumerator<T> GetEnumerator()
        {
            EnumerationCount++;
            return ((IEnumerable<T>)_items).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
