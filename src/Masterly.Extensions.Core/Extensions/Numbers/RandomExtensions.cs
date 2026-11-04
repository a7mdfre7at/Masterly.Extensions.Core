using System.Collections.Generic;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for <see cref="Random"/>: picking, shuffling and generating values of common types.
/// Every method draws from the <see cref="Random"/> it is given, so a seeded instance gives repeatable results.
/// None of them is cryptographically secure.
/// </summary>
public static class RandomExtensions
{
    private const string AlphanumericAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    private const int GuidByteCount = 16;
    private const int GuidVersionByteIndex = 7;
    private const int GuidVariantByteIndex = 8;

    /// <summary>
    /// Picks one item at random.
    /// </summary>
    /// <example><c>random.NextItem(names)</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="random">The random source.</param>
    /// <param name="items">The items to pick from.</param>
    /// <returns>One of the items, each equally likely.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> or <paramref name="items"/> is
    /// <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="items"/> is empty.</exception>
    public static T NextItem<T>(this Random random, IReadOnlyList<T> items)
    {
        Check.NotNull(random);
        Check.NotNull(items);
        if (items.Count == 0)
        {
            throw new ArgumentException("There are no items to pick from.", nameof(items));
        }

        return items[random.Next(items.Count)];
    }

    /// <summary>
    /// Picks one of two or more values at random.
    /// </summary>
    /// <remarks>
    /// The first two values are separate parameters on purpose: a single <c>params</c> array would make
    /// <c>random.NextItem(list)</c> bind to this overload with <c>T</c> = the list type and return the list itself.
    /// </remarks>
    /// <example><c>random.NextItem("red", "green", "blue")</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="random">The random source.</param>
    /// <param name="first">The first candidate.</param>
    /// <param name="second">The second candidate.</param>
    /// <param name="others">Any further candidates.</param>
    /// <returns>One of the values, each equally likely.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> or <paramref name="others"/> is
    /// <c>null</c>.</exception>
    public static T NextItem<T>(this Random random, T first, T second, params T[] others)
    {
        Check.NotNull(random);
        Check.NotNull(others);

        int index = random.Next(others.Length + 2);
        return index switch
        {
            0 => first,
            1 => second,
            _ => others[index - 2],
        };
    }

    /// <summary>
    /// Picks <paramref name="count"/> distinct items (no item is picked twice), in random order.
    /// </summary>
    /// <example><c>random.NextItems(deck, 5)</c> deals a hand of five different cards.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="random">The random source.</param>
    /// <param name="items">The items to pick from. The list is not modified.</param>
    /// <param name="count">How many to pick; 0 returns an empty list.</param>
    /// <returns>The picked items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> or <paramref name="items"/> is
    /// <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="count"/> is negative or greater than the number of items.
    /// </exception>
    public static IReadOnlyList<T> NextItems<T>(this Random random, IReadOnlyList<T> items, int count)
    {
        Check.NotNull(random);
        Check.NotNull(items);
        Check.InRange(count, 0, items.Count);

        T[] pool = new T[items.Count];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = items[i];
        }

        // Partial Fisher-Yates: after 'count' steps the first 'count' slots hold a uniform random sample.
        T[] picked = new T[count];
        for (int i = 0; i < count; i++)
        {
            int j = random.Next(i, pool.Length);
            (pool[i], pool[j]) = (pool[j], pool[i]);
            picked[i] = pool[i];
        }

        return picked;
    }

    /// <summary>
    /// Flips a fair coin.
    /// </summary>
    /// <param name="random">The random source.</param>
    /// <returns><c>true</c> or <c>false</c> with equal probability.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    public static bool NextBool(this Random random)
    {
        Check.NotNull(random);

        return random.Next(2) == 1;
    }

    /// <summary>
    /// Returns <c>true</c> with the given probability.
    /// </summary>
    /// <example><c>random.NextBool(0.1)</c> is <c>true</c> about one time in ten.</example>
    /// <param name="random">The random source.</param>
    /// <param name="probabilityOfTrue">The chance of <c>true</c>, from 0 (never) to 1 (always).</param>
    /// <returns><c>true</c> with probability <paramref name="probabilityOfTrue"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="probabilityOfTrue"/> is not between 0 and
    /// 1.</exception>
    public static bool NextBool(this Random random, double probabilityOfTrue)
    {
        Check.NotNull(random);
        if (!(probabilityOfTrue >= 0 && probabilityOfTrue <= 1))
        {
            throw new ArgumentOutOfRangeException(
                nameof(probabilityOfTrue),
                probabilityOfTrue,
                "Probability must be between 0 and 1.");
        }

        return random.NextDouble() < probabilityOfTrue;
    }

    /// <summary>
    /// Returns a double in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>).
    /// </summary>
    /// <example><c>random.NextDouble(-1.0, 1.0)</c>.</example>
    /// <param name="random">The random source.</param>
    /// <param name="minInclusive">The lower bound, included.</param>
    /// <param name="maxExclusive">The upper bound, excluded. Equal to the lower bound returns the lower bound.</param>
    /// <returns>A uniformly distributed value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxExclusive"/> is less than <paramref name="minInclusive"/>, or a bound is NaN or infinite.
    /// </exception>
    public static double NextDouble(this Random random, double minInclusive, double maxExclusive)
    {
        Check.NotNull(random);
        if (double.IsNaN(minInclusive) || double.IsInfinity(minInclusive))
        {
            throw new ArgumentOutOfRangeException(nameof(minInclusive), minInclusive, "Bound must be a finite number.");
        }

        if (!(maxExclusive >= minInclusive) || double.IsInfinity(maxExclusive))
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxExclusive),
                maxExclusive,
                "Upper bound must be a finite number not less than the lower bound.");
        }

        double result = minInclusive + (random.NextDouble() * (maxExclusive - minInclusive));

        // Rounding can land exactly on the excluded bound when the range is tiny; keep the contract.
        return result < maxExclusive ? result : minInclusive;
    }

    /// <summary>
    /// Returns a decimal in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>), with the
    /// resolution of a <see cref="double"/> (about 15 significant digits).
    /// </summary>
    /// <example><c>random.NextDecimal(0m, 100m)</c> for a price.</example>
    /// <param name="random">The random source.</param>
    /// <param name="minInclusive">The lower bound, included.</param>
    /// <param name="maxExclusive">The upper bound, excluded. Equal to the lower bound returns the lower bound.</param>
    /// <returns>A uniformly distributed value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive"/> is less than
    /// <paramref name="minInclusive"/>.</exception>
    public static decimal NextDecimal(this Random random, decimal minInclusive, decimal maxExclusive)
    {
        Check.NotNull(random);
        if (maxExclusive < minInclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxExclusive),
                maxExclusive,
                "Upper bound must not be less than the lower bound.");
        }

        // (1 - f) * min + f * max never overflows, unlike max - min for the full decimal range.
        decimal fraction = (decimal)random.NextDouble();
        decimal result = ((1m - fraction) * minInclusive) + (fraction * maxExclusive);
        return result < maxExclusive ? result : minInclusive;
    }

    /// <summary>
    /// Returns a string of random ASCII letters and digits (A–Z, a–z, 0–9).
    /// </summary>
    /// <example><c>random.NextString(8)</c> → <c>"k3Jd0qXa"</c>.</example>
    /// <param name="random">The random source.</param>
    /// <param name="length">The number of characters; 0 returns an empty string.</param>
    /// <returns>The random string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is negative.</exception>
    public static string NextString(this Random random, int length)
    {
        return random.NextString(length, AlphanumericAlphabet);
    }

    /// <summary>
    /// Returns a string of random characters drawn from <paramref name="alphabet"/>.
    /// </summary>
    /// <example><c>random.NextString(6, "0123456789")</c> → <c>"502913"</c>.</example>
    /// <param name="random">The random source.</param>
    /// <param name="length">The number of characters; 0 returns an empty string.</param>
    /// <param name="alphabet">The characters to choose from. Repeated characters are more likely.</param>
    /// <returns>The random string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> or <paramref name="alphabet"/> is
    /// <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is negative.</exception>
    /// <exception cref="ArgumentException"><paramref name="alphabet"/> is empty.</exception>
    public static string NextString(this Random random, int length, string alphabet)
    {
        Check.NotNull(random);
        Check.NotNegative(length);
        Check.NotNull(alphabet);
        if (alphabet.Length == 0)
        {
            throw new ArgumentException("The alphabet must contain at least one character.", nameof(alphabet));
        }

        char[] characters = new char[length];
        for (int i = 0; i < characters.Length; i++)
        {
            characters[i] = alphabet[random.Next(alphabet.Length)];
        }

        return new string(characters);
    }

    /// <summary>
    /// Picks one of the declared members of an enum.
    /// </summary>
    /// <example><c>random.NextEnum&lt;DayOfWeek&gt;()</c>.</example>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="random">The random source.</param>
    /// <returns>A declared member, each equally likely (members that share a value count once per
    /// declaration).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException"><typeparamref name="T"/> declares no members.</exception>
    public static T NextEnum<T>(this Random random)
        where T : struct, Enum
    {
        Check.NotNull(random);

#if NET5_0_OR_GREATER
        T[] members = Enum.GetValues<T>();
#else
        T[] members = (T[])Enum.GetValues(typeof(T));
#endif
        if (members.Length == 0)
        {
            throw new InvalidOperationException($"Enum '{typeof(T)}' declares no members.");
        }

        return members[random.Next(members.Length)];
    }

    /// <summary>
    /// Returns a point in time in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>) with tick
    /// precision. The result has the <see cref="DateTime.Kind"/> of <paramref name="minInclusive"/>.
    /// </summary>
    /// <example><c>random.NextDateTime(new DateTime(2024, 1, 1), new DateTime(2025, 1, 1))</c>.</example>
    /// <param name="random">The random source.</param>
    /// <param name="minInclusive">The earliest value, included.</param>
    /// <param name="maxExclusive">The upper bound, excluded. Equal to the lower bound returns the lower bound.</param>
    /// <returns>A uniformly distributed value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive"/> is earlier than
    /// <paramref name="minInclusive"/>.</exception>
    public static DateTime NextDateTime(this Random random, DateTime minInclusive, DateTime maxExclusive)
    {
        Check.NotNull(random);
        if (maxExclusive < minInclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxExclusive),
                maxExclusive,
                "Upper bound must not be earlier than the lower bound.");
        }

        long ticks = minInclusive.Ticks + NextInt64Below(random, maxExclusive.Ticks - minInclusive.Ticks);
        return new DateTime(ticks, minInclusive.Kind);
    }

    /// <summary>
    /// Returns a duration in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>) with tick precision.
    /// </summary>
    /// <example><c>random.NextTimeSpan(TimeSpan.Zero, TimeSpan.FromHours(1))</c>.</example>
    /// <param name="random">The random source.</param>
    /// <param name="minInclusive">The shortest value, included.</param>
    /// <param name="maxExclusive">The upper bound, excluded. Equal to the lower bound returns the lower bound.</param>
    /// <returns>A uniformly distributed value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive"/> is less than
    /// <paramref name="minInclusive"/>.</exception>
    public static TimeSpan NextTimeSpan(this Random random, TimeSpan minInclusive, TimeSpan maxExclusive)
    {
        Check.NotNull(random);
        if (maxExclusive < minInclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxExclusive),
                maxExclusive,
                "Upper bound must not be less than the lower bound.");
        }

        long ticks = minInclusive.Ticks + NextInt64Below(random, maxExclusive.Ticks - minInclusive.Ticks);
        return TimeSpan.FromTicks(ticks);
    }

    /// <summary>
    /// Returns a normally distributed value with mean 0 and standard deviation 1 (Box–Muller transform).
    /// </summary>
    /// <param name="random">The random source.</param>
    /// <returns>A standard normal sample.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    public static double NextGaussian(this Random random)
    {
        Check.NotNull(random);

        // 1 - NextDouble() is in (0, 1], which keeps the logarithm finite.
        double radius = Math.Sqrt(-2.0 * Math.Log(1.0 - random.NextDouble()));
        double angle = 2.0 * Math.PI * random.NextDouble();
        return radius * Math.Cos(angle);
    }

    /// <summary>
    /// Returns a normally distributed value with the given mean and standard deviation.
    /// </summary>
    /// <example><c>random.NextGaussian(mean: 170, standardDeviation: 10)</c> for heights in centimetres.</example>
    /// <param name="random">The random source.</param>
    /// <param name="mean">The centre of the distribution.</param>
    /// <param name="standardDeviation">The spread; 0 always returns <paramref name="mean"/>.</param>
    /// <returns>A normal sample.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="standardDeviation"/> is negative or
    /// NaN.</exception>
    public static double NextGaussian(this Random random, double mean, double standardDeviation)
    {
        Check.NotNull(random);
        if (!(standardDeviation >= 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(standardDeviation),
                standardDeviation,
                "Standard deviation cannot be negative.");
        }

        return mean + (standardDeviation * random.NextGaussian());
    }

    /// <summary>
    /// Shuffles the list in place (Fisher–Yates), so every ordering is equally likely.
    /// </summary>
    /// <remarks>
    /// On .NET 8+ an array argument binds to the built-in <c>Random.Shuffle(T[])</c> instance method instead;
    /// both do the same thing. Pass a <see cref="List{T}"/> or any other <see cref="IList{T}"/> to use this one.
    /// </remarks>
    /// <example><c>random.Shuffle(deck)</c>.</example>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="random">The random source.</param>
    /// <param name="list">The list to reorder.</param>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> or <paramref name="list"/> is
    /// <c>null</c>.</exception>
    public static void Shuffle<T>(this Random random, IList<T> list)
    {
        Check.NotNull(random);
        Check.NotNull(list);

        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <summary>
    /// Returns a <see cref="Guid"/> built from 16 random bytes, with the version and variant bits of a
    /// version 4 GUID. It is repeatable for a seeded <see cref="Random"/> and <b>not</b> cryptographically random,
    /// so use it for test data, not for identifiers that must be unguessable.
    /// </summary>
    /// <example><c>new Random(42).NextGuid()</c> gives the same id on every run.</example>
    /// <param name="random">The random source.</param>
    /// <returns>A GUID that looks like a version 4 GUID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> is <c>null</c>.</exception>
    public static Guid NextGuid(this Random random)
    {
        Check.NotNull(random);

        byte[] bytes = new byte[GuidByteCount];
        random.NextBytes(bytes);
        bytes[GuidVersionByteIndex] = (byte)((bytes[GuidVersionByteIndex] & 0x0F) | 0x40);
        bytes[GuidVariantByteIndex] = (byte)((bytes[GuidVariantByteIndex] & 0x3F) | 0x80);
        return new Guid(bytes);
    }

    // Uniform value in [0, exclusiveUpperBound); 0 when the bound is 0.
    private static long NextInt64Below(Random random, long exclusiveUpperBound)
    {
        if (exclusiveUpperBound <= 0)
        {
            return 0;
        }

#if NET6_0_OR_GREATER
        return random.NextInt64(exclusiveUpperBound);
#else
        // Rejection sampling over 64 random bits avoids the modulo bias of a plain remainder.
        ulong bound = (ulong)exclusiveUpperBound;
        ulong limit = ulong.MaxValue - (ulong.MaxValue % bound);
        byte[] buffer = new byte[sizeof(ulong)];
        while (true)
        {
            random.NextBytes(buffer);
            ulong candidate = BitConverter.ToUInt64(buffer, 0);
            if (candidate < limit)
            {
                return (long)(candidate % bound);
            }
        }
#endif
    }
}
