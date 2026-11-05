using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Numbers;

public sealed class RandomExtensionsTests
{
    private const int Seed = 42;

    [Fact]
    public void NextItem_WhenListHasItems_ShouldReturnOneOfThem()
    {
        // Arrange
        Random random = new Random(Seed);
        List<string> items = new List<string> { "red", "green", "blue" };

        // Act
        string result = random.NextItem(items);

        // Assert
        items.ShouldContain(result);
    }

    [Fact]
    public void NextItem_WhenSeedIsTheSame_ShouldReturnTheSameItem()
    {
        // Arrange
        List<int> items = Enumerable.Range(1, 100).ToList();

        // Act
        int first = new Random(Seed).NextItem(items);
        int second = new Random(Seed).NextItem(items);

        // Assert
        first.ShouldBe(second);
    }

    [Fact]
    public void NextItem_WhenCalledManyTimes_ShouldEventuallyReturnEveryItem()
    {
        // Arrange
        Random random = new Random(Seed);
        int[] items = { 1, 2, 3, 4 };

        // Act
        HashSet<int> seen = Enumerable.Range(0, 200).Select(_ => random.NextItem(items)).ToHashSet();

        // Assert
        seen.ShouldBe(items, ignoreOrder: true);
    }

    [Fact]
    public void NextItem_WhenListIsEmpty_ShouldThrowArgumentException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextItem(new List<int>());

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("items");
    }

    [Fact]
    public void NextItem_WhenListIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextItem((IReadOnlyList<int>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("items");
    }

    [Fact]
    public void NextItem_WhenRandomIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = null!;

        // Act
        Action act = () => random.NextItem(new List<int> { 1 });

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("random");
    }

    [Fact]
    public void NextItem_WhenGivenSeparateValues_ShouldReturnOneOfThem()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        HashSet<string> seen = Enumerable.Range(0, 200).Select(_ => random.NextItem("a", "b", "c")).ToHashSet();

        // Assert
        seen.ShouldBe(new[] { "a", "b", "c" }, ignoreOrder: true);
    }

    [Fact]
    public void NextItem_WhenGivenExactlyTwoValues_ShouldReturnBothOverTime()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        HashSet<int> seen = Enumerable.Range(0, 100).Select(_ => random.NextItem(1, 2)).ToHashSet();

        // Assert
        seen.ShouldBe(new[] { 1, 2 }, ignoreOrder: true);
    }

    [Fact]
    public void NextItem_WhenOthersIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextItem("a", "b", null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("others");
    }

    [Fact]
    public void NextItems_ShouldReturnDistinctItemsFromTheSource()
    {
        // Arrange
        Random random = new Random(Seed);
        List<int> deck = Enumerable.Range(1, 52).ToList();

        // Act
        IReadOnlyList<int> hand = random.NextItems(deck, 5);

        // Assert
        hand.Count().ShouldBe(5);
        hand.ShouldBeUnique();
        hand.ShouldBeSubsetOf(deck);
    }

    [Fact]
    public void NextItems_WhenCountEqualsSourceSize_ShouldReturnAPermutation()
    {
        // Arrange
        Random random = new Random(Seed);
        List<int> source = Enumerable.Range(1, 10).ToList();

        // Act
        IReadOnlyList<int> result = random.NextItems(source, source.Count);

        // Assert
        result.ShouldBe(source, ignoreOrder: true);
    }

    [Fact]
    public void NextItems_ShouldNotModifyTheSource()
    {
        // Arrange
        Random random = new Random(Seed);
        List<int> source = Enumerable.Range(1, 10).ToList();

        // Act
        random.NextItems(source, 10);

        // Assert
        source.ShouldBe(Enumerable.Range(1, 10));
    }

    [Fact]
    public void NextItems_WhenCountIsZero_ShouldReturnEmptyList()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        IReadOnlyList<int> result = random.NextItems(new List<int> { 1, 2 }, 0);

        // Assert
        result.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void NextItems_WhenCountIsOutOfRange_ShouldThrowArgumentOutOfRangeException(int count)
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextItems(new List<int> { 1, 2 }, count);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("count");
    }

    [Fact]
    public void NextItems_WhenListIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextItems<int>(null!, 0);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("items");
    }

    [Fact]
    public void NextBool_WhenCalledManyTimes_ShouldReturnBothValues()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        HashSet<bool> seen = Enumerable.Range(0, 100).Select(_ => random.NextBool()).ToHashSet();

        // Assert
        seen.ShouldBe(new[] { true, false }, ignoreOrder: true);
    }

    [Fact]
    public void NextBool_WhenProbabilityIsZero_ShouldAlwaysReturnFalse()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        bool[] results = Enumerable.Range(0, 100).Select(_ => random.NextBool(0)).ToArray();

        // Assert
        results.ShouldAllBe(item => item == false);
    }

    [Fact]
    public void NextBool_WhenProbabilityIsOne_ShouldAlwaysReturnTrue()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        bool[] results = Enumerable.Range(0, 100).Select(_ => random.NextBool(1)).ToArray();

        // Assert
        results.ShouldAllBe(item => item == true);
    }

    [Fact]
    public void NextBool_WhenProbabilityIsLow_ShouldMostlyReturnFalse()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        int trueCount = Enumerable.Range(0, 1000).Count(_ => random.NextBool(0.1));

        // Assert
        trueCount.ShouldBeInRange(50, 150);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    [InlineData(double.NaN)]
    public void NextBool_WhenProbabilityIsOutOfRange_ShouldThrowArgumentOutOfRangeException(double probability)
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextBool(probability);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("probabilityOfTrue");
    }

    [Fact]
    public void NextDouble_ShouldStayWithinBounds()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        double[] results = Enumerable.Range(0, 1000).Select(_ => random.NextDouble(-2.5, 2.5)).ToArray();

        // Assert
        results.ShouldAllBe(value => value >= -2.5 && value < 2.5);
        results.ShouldContain(value => value < 0);
        results.ShouldContain(value => value > 0);
    }

    [Fact]
    public void NextDouble_WhenBoundsAreEqual_ShouldReturnTheBound()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        double result = random.NextDouble(3.5, 3.5);

        // Assert
        result.ShouldBe(3.5);
    }

    [Fact]
    public void NextDouble_WhenMaxIsLessThanMin_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextDouble(1, 0);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxExclusive");
    }

    [Fact]
    public void NextDouble_WhenMinIsNaN_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextDouble(double.NaN, 1);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("minInclusive");
    }

    [Fact]
    public void NextDecimal_ShouldStayWithinBounds()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        decimal[] results = Enumerable.Range(0, 1000).Select(_ => random.NextDecimal(10m, 20m)).ToArray();

        // Assert
        results.ShouldAllBe(value => value >= 10m && value < 20m);
        results.ShouldContain(value => value < 15m);
        results.ShouldContain(value => value > 15m);
    }

    [Fact]
    public void NextDecimal_WhenRangeIsTheWholeDecimalRange_ShouldNotOverflow()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextDecimal(decimal.MinValue, decimal.MaxValue);

        // Assert
        Should.NotThrow(act);
    }

    [Fact]
    public void NextDecimal_WhenBoundsAreEqual_ShouldReturnTheBound()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        decimal result = random.NextDecimal(7m, 7m);

        // Assert
        result.ShouldBe(7m);
    }

    [Fact]
    public void NextDecimal_WhenMaxIsLessThanMin_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextDecimal(1m, 0m);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxExclusive");
    }

    [Fact]
    public void NextString_ShouldReturnAlphanumericTextOfTheRequestedLength()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        string result = random.NextString(64);

        // Assert
        result.Length.ShouldBe(64);
        result.ShouldMatch("^[A-Za-z0-9]+$");
    }

    [Fact]
    public void NextString_WhenSeedIsTheSame_ShouldReturnTheSameText()
    {
        // Act
        string first = new Random(Seed).NextString(16);
        string second = new Random(Seed).NextString(16);

        // Assert
        first.ShouldBe(second);
    }

    [Fact]
    public void NextString_WhenLengthIsZero_ShouldReturnEmptyString()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        string result = random.NextString(0);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void NextString_WhenLengthIsNegative_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextString(-1);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("length");
    }

    [Fact]
    public void NextString_WhenAlphabetIsGiven_ShouldOnlyUseItsCharacters()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        string result = random.NextString(50, "ab");

        // Assert
        result.Length.ShouldBe(50);
        result.ShouldMatch("^[ab]+$");
        result.ShouldContain("a", Case.Sensitive);
        result.ShouldContain("b", Case.Sensitive);
    }

    [Fact]
    public void NextString_WhenAlphabetIsEmpty_ShouldThrowArgumentException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextString(5, string.Empty);

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("alphabet");
    }

    [Fact]
    public void NextString_WhenAlphabetIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextString(5, null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("alphabet");
    }

    [Fact]
    public void NextEnum_ShouldReturnDeclaredMembersOnly()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        DayOfWeek[] results = Enumerable.Range(0, 500).Select(_ => random.NextEnum<DayOfWeek>()).ToArray();

        // Assert
        results.ShouldAllBe(day => Enum.IsDefined(typeof(DayOfWeek), day));
        results.Distinct().Count().ShouldBe(7);
    }

    [Fact]
    public void NextEnum_WhenSeedIsTheSame_ShouldReturnTheSameMember()
    {
        // Act
        DayOfWeek first = new Random(Seed).NextEnum<DayOfWeek>();
        DayOfWeek second = new Random(Seed).NextEnum<DayOfWeek>();

        // Assert
        first.ShouldBe(second);
    }

    [Fact]
    public void NextDateTime_ShouldStayWithinBoundsAndKeepTheKind()
    {
        // Arrange
        Random random = new Random(Seed);
        DateTime min = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime max = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Act
        DateTime[] results = Enumerable.Range(0, 500).Select(_ => random.NextDateTime(min, max)).ToArray();

        // Assert
        results.ShouldAllBe(value => value >= min && value < max && value.Kind == DateTimeKind.Utc);
        results.Select(value => value.Month).Distinct().Count().ShouldBeGreaterThan(6);
    }

    [Fact]
    public void NextDateTime_WhenBoundsAreEqual_ShouldReturnTheBound()
    {
        // Arrange
        Random random = new Random(Seed);
        DateTime bound = new DateTime(2024, 6, 15, 12, 30, 0, DateTimeKind.Local);

        // Act
        DateTime result = random.NextDateTime(bound, bound);

        // Assert
        result.ShouldBe(bound);
        result.Kind.ShouldBe(DateTimeKind.Local);
    }

    [Fact]
    public void NextDateTime_WhenMaxIsEarlierThanMin_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextDateTime(new DateTime(2025, 1, 1), new DateTime(2024, 1, 1));

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxExclusive");
    }

    [Fact]
    public void NextTimeSpan_ShouldStayWithinBounds()
    {
        // Arrange
        Random random = new Random(Seed);
        TimeSpan min = TimeSpan.FromMinutes(5);
        TimeSpan max = TimeSpan.FromHours(1);

        // Act
        TimeSpan[] results = Enumerable.Range(0, 500).Select(_ => random.NextTimeSpan(min, max)).ToArray();

        // Assert
        results.ShouldAllBe(value => value >= min && value < max);
        results.ShouldContain(value => value < TimeSpan.FromMinutes(30));
        results.ShouldContain(value => value > TimeSpan.FromMinutes(30));
    }

    [Fact]
    public void NextTimeSpan_WhenBoundsAreEqual_ShouldReturnTheBound()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        TimeSpan result = random.NextTimeSpan(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(3));

        // Assert
        result.ShouldBe(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void NextTimeSpan_WhenMaxIsLessThanMin_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextTimeSpan(TimeSpan.FromHours(1), TimeSpan.Zero);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("maxExclusive");
    }

    [Fact]
    public void NextGaussian_ShouldHaveMeanZeroAndUnitStandardDeviation()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        double[] samples = Enumerable.Range(0, 20000).Select(_ => random.NextGaussian()).ToArray();

        // Assert
        double mean = samples.Average();
        double standardDeviation = Math.Sqrt(samples.Average(value => (value - mean) * (value - mean)));
        mean.ShouldBe(0, 0.05);
        standardDeviation.ShouldBe(1, 0.05);
    }

    [Fact]
    public void NextGaussian_WhenMeanAndDeviationAreGiven_ShouldScaleAndShift()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        double[] samples = Enumerable.Range(0, 20000).Select(_ => random.NextGaussian(170, 10)).ToArray();

        // Assert
        double mean = samples.Average();
        double standardDeviation = Math.Sqrt(samples.Average(value => (value - mean) * (value - mean)));
        mean.ShouldBe(170, 0.5);
        standardDeviation.ShouldBe(10, 0.5);
    }

    [Fact]
    public void NextGaussian_WhenStandardDeviationIsZero_ShouldReturnTheMean()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        double result = random.NextGaussian(42, 0);

        // Assert
        result.ShouldBe(42);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    public void NextGaussian_WhenStandardDeviationIsInvalid_ShouldThrowArgumentOutOfRangeException(double deviation)
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.NextGaussian(0, deviation);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("standardDeviation");
    }

    [Fact]
    public void NextGaussian_WhenRandomIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = null!;

        // Act
        Action act = () => random.NextGaussian();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("random");
    }

    [Fact]
    public void Shuffle_ShouldReorderTheListInPlaceKeepingEveryItem()
    {
        // Arrange
        Random random = new Random(Seed);
        List<int> original = Enumerable.Range(1, 20).ToList();
        List<int> list = new List<int>(original);

        // Act
        random.Shuffle(list);

        // Assert
        list.ShouldBe(original, ignoreOrder: true);
        list.ShouldNotBe(original);
    }

    [Fact]
    public void Shuffle_WhenSeedIsTheSame_ShouldProduceTheSameOrder()
    {
        // Arrange
        List<int> first = Enumerable.Range(1, 20).ToList();
        List<int> second = Enumerable.Range(1, 20).ToList();

        // Act
        new Random(Seed).Shuffle(first);
        new Random(Seed).Shuffle(second);

        // Assert
        first.ShouldBe(second);
    }

    [Fact]
    public void Shuffle_WhenListIsEmpty_ShouldDoNothing()
    {
        // Arrange
        Random random = new Random(Seed);
        List<int> list = new List<int>();

        // Act
        random.Shuffle(list);

        // Assert
        list.ShouldBeEmpty();
    }

    [Fact]
    public void Shuffle_WhenListIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Action act = () => random.Shuffle<int>((IList<int>)null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("list");
    }

    [Fact]
    public void NextGuid_WhenSeedIsTheSame_ShouldReturnTheSameGuid()
    {
        // Act
        Guid first = new Random(Seed).NextGuid();
        Guid second = new Random(Seed).NextGuid();

        // Assert
        first.ShouldBe(second);
        first.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void NextGuid_WhenCalledTwice_ShouldReturnDifferentGuids()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        Guid first = random.NextGuid();
        Guid second = random.NextGuid();

        // Assert
        first.ShouldNotBe(second);
    }

    [Fact]
    public void NextGuid_ShouldLookLikeAVersion4Guid()
    {
        // Arrange
        Random random = new Random(Seed);

        // Act
        string[] results = Enumerable.Range(0, 50).Select(_ => random.NextGuid().ToString("D")).ToArray();

        // Assert
        results.ShouldAllBe(text => text[14] == '4');
        results.ShouldAllBe(text => "89ab".Contains(text[19]));
    }

    [Fact]
    public void NextGuid_WhenRandomIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Random random = null!;

        // Act
        Action act = () => random.NextGuid();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("random");
    }

    [Fact]
    public void NextEnum_WhenEnumDeclaresNoMembers_ShouldThrowInvalidOperationException()
    {
        // Arrange
        Random random = new Random(1);

        // Act
        Action act = () => random.NextEnum<NoMembers>();

        // Assert
        Should.Throw<InvalidOperationException>(act).Message.ShouldMatchWildcard("*NoMembers*declares no members*");
    }

    [Fact]
    public void NextTimeSpan_WhenTheFirstDrawFallsInTheBiasedTail_ShouldDrawAgain()
    {
        // Arrange: the netstandard2.1 build rejects an all-ones draw (it would bias the remainder) and draws
        // again; the .NET 10 build delegates to Random.NextInt64, which the stub also answers with 0.
        TailFirstRandom random = new TailFirstRandom();

        // Act
        TimeSpan result = random.NextTimeSpan(TimeSpan.Zero, TimeSpan.FromTicks(10));

        // Assert
        result.ShouldBe(TimeSpan.Zero);
    }

    private enum NoMembers
    {
    }

    // The first NextBytes call returns all ones (in the rejected tail); later calls return zeros.
    private sealed class TailFirstRandom : Random
    {
        private int _draws;

        public override void NextBytes(byte[] buffer)
        {
            buffer.AsSpan().Fill(_draws++ == 0 ? byte.MaxValue : byte.MinValue);
        }

        public override long NextInt64(long maxValue)
        {
            return 0;
        }
    }
}
