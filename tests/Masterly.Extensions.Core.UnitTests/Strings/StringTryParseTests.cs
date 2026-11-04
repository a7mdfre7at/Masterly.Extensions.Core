using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Strings;

public sealed class StringTryParseTests
{
    [Theory]
    [InlineData("42", 42)]
    [InlineData("-7", -7)]
    [InlineData("  42  ", 42)]
    [InlineData("+5", 5)]
    [InlineData("2147483647", int.MaxValue)]
    public void TryParseInt_WhenTextIsAnInteger_ShouldReturnTheValue(string text, int expected)
    {
        // Act
        int? result = text.TryParse<int>();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("4 2")]
    [InlineData("1.5")]
    [InlineData("99999999999")]
    [InlineData("0x10")]
    public void TryParseInt_WhenTextIsNotAValidInteger_ShouldReturnNull(string text)
    {
        // Act
        int? result = text.TryParse<int>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void TryParseInt_WhenTextIsNullOrWhiteSpace_ShouldReturnNull(string? text)
    {
        // Act
        int? result = text.TryParse<int>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseLong_WhenTextIsLargerThanInt_ShouldReturnTheValue()
    {
        // Act
        long? result = "99999999999".TryParse<long>();

        // Assert
        result.Should().Be(99_999_999_999L);
    }

    [Theory]
    [InlineData("-32768", short.MinValue)]
    [InlineData("32767", short.MaxValue)]
    public void TryParseShort_WhenTextIsInRange_ShouldReturnTheValue(string text, short expected)
    {
        // Act
        short? result = text.TryParse<short>();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void TryParseShort_WhenTextOverflows_ShouldReturnNull()
    {
        // Act
        short? result = "32768".TryParse<short>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("255", (byte)255)]
    [InlineData("0", (byte)0)]
    public void TryParseByte_WhenTextIsInRange_ShouldReturnTheValue(string text, byte expected)
    {
        // Act
        byte? result = text.TryParse<byte>();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("256")]
    [InlineData("-1")]
    public void TryParseByte_WhenTextIsOutOfRange_ShouldReturnNull(string text)
    {
        // Act
        byte? result = text.TryParse<byte>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("-0.25", -0.25)]
    [InlineData("1e3", 1000.0)]
    public void TryParseDouble_WhenTextIsANumber_ShouldReturnTheValue(string text, double expected)
    {
        // Act
        double? result = text.TryParse<double>();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void TryParseDouble_WhenCultureIsGerman_ShouldStillUseTheInvariantDecimalPoint()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        double? result = "1.5".TryParse<double>();

        // Assert
        result.Should().Be(1.5);
    }

    [Theory]
    [InlineData("1,5")]
    [InlineData("1,000.5")]
    public void TryParseDouble_WhenTextHasACommaSeparator_ShouldReturnNullInsteadOfGuessing(string text)
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        double? result = text.TryParse<double>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("1,5")]
    [InlineData("-1,234.5")]
    public void TryParseDecimal_WhenTextHasACommaSeparator_ShouldReturnNullInsteadOfGuessing(string text)
    {
        // Act
        decimal? result = text.TryParse<decimal>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("42")]
    [InlineData("-1")]
    public void TryParseEnum_WhenNumberIsNotADefinedMember_ShouldReturnNull(string text)
    {
        // Act
        DayOfWeek? result = text.TryParse<DayOfWeek>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("3", FileShare.Read | FileShare.Write)]
    [InlineData("Read, Write", FileShare.Read | FileShare.Write)]
    public void TryParseEnum_WhenFlagsValueIsACombinationOfMembers_ShouldReturnIt(string text, FileShare expected)
    {
        // Act
        FileShare? result = text.TryParse<FileShare>();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void TryParseEnum_WhenFlagsValueHasAnUnknownBit_ShouldReturnNull()
    {
        // Act
        FileShare? result = "64".TryParse<FileShare>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseFloat_WhenTextIsANumber_ShouldReturnTheValue()
    {
        // Act
        float? result = "2.5".TryParse<float>();

        // Assert
        result.Should().Be(2.5f);
    }

    [Theory]
    [InlineData("19.99", "19.99")]
    [InlineData("-1234.5", "-1234.5")]
    [InlineData(" 0.1 ", "0.1")]
    public void TryParseDecimal_WhenTextIsANumber_ShouldReturnTheValue(string text, string expected)
    {
        // Act
        decimal? result = text.TryParse<decimal>();

        // Assert
        result.Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("5-")]
    [InlineData("5 -")]
    [InlineData("(5)")]
    public void TryParseDecimal_WhenSignIsNotLeading_ShouldReturnNull(string text)
    {
        // Act
        decimal? result = text.TryParse<decimal>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseDecimal_WhenTextUsesExponentNotation_ShouldReturnNull()
    {
        // Act
        decimal? result = "1e3".TryParse<decimal>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("False", false)]
    [InlineData(" TRUE ", true)]
    public void TryParseBool_WhenTextIsABoolean_ShouldReturnTheValue(string text, bool expected)
    {
        // Act
        bool? result = text.TryParse<bool>();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("1")]
    public void TryParseBool_WhenTextIsNotTrueOrFalse_ShouldReturnNull(string text)
    {
        // Act
        bool? result = text.TryParse<bool>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("3f2504e0-4f89-11d3-9a0c-0305e82c3301")]
    [InlineData("{3F2504E0-4F89-11D3-9A0C-0305E82C3301}")]
    [InlineData("3f2504e04f8911d39a0c0305e82c3301")]
    public void TryParseGuid_WhenTextIsAGuid_ShouldReturnTheValue(string text)
    {
        // Act
        Guid? result = text.TryParse<Guid>();

        // Assert
        result.Should().Be(new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301"));
    }

    [Fact]
    public void TryParseGuid_WhenTextIsNotAGuid_ShouldReturnNull()
    {
        // Act
        Guid? result = "not-a-guid".TryParse<Guid>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseDateTime_WhenTextIsUtcIso8601_ShouldReturnAUtcValue()
    {
        // Act
        DateTime? result = "2024-01-15T10:30:00Z".TryParse<DateTime>();

        // Assert
        result.Should().Be(new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc));
        result!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData("2024-01-15T10:30:00+03:00")]
    [InlineData("2024-01-15T05:30:00-02:00")]
    [InlineData("2024-01-15T07:30:00+00:00")]
    [InlineData("2024-01-15T07:30:00Z")]
    public void TryParseDateTime_WhenTextHasAnOffset_ShouldReturnTheUtcInstantWithoutUsingTheLocalTimeZone(
        string text)
    {
        // Act
        DateTime? result = text.TryParse<DateTime>();

        // Assert
        result.Should().Be(new DateTime(2024, 1, 15, 7, 30, 0, DateTimeKind.Utc));
        result!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void TryParseDateTime_WhenTextHasNoOffset_ShouldKeepTheWallTimeAsUnspecified()
    {
        // Act
        DateTime? result = "2024-01-15T10:30:00".TryParse<DateTime>();

        // Assert
        result.Should().Be(new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Unspecified));
        result!.Value.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Fact]
    public void TryParseDateTime_WhenCultureIsGerman_ShouldStillUseTheInvariantFormat()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");

        // Act
        DateTime? result = "01/02/2024".TryParse<DateTime>();

        // Assert
        result.Should().Be(new DateTime(2024, 1, 2));
    }

    [Fact]
    public void TryParseDateTime_WhenTextIsNotADate_ShouldReturnNull()
    {
        // Act
        DateTime? result = "2024-13-45".TryParse<DateTime>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseDateTimeOffset_WhenTextHasAnOffset_ShouldKeepTheOffset()
    {
        // Act
        DateTimeOffset? result = "2024-01-15T10:30:00+03:00".TryParse<DateTimeOffset>();

        // Assert
        result.Should().Be(new DateTimeOffset(2024, 1, 15, 10, 30, 0, TimeSpan.FromHours(3)));
        result!.Value.Offset.Should().Be(TimeSpan.FromHours(3));
    }

    [Fact]
    public void TryParseDateTimeOffset_WhenTextHasNoOffset_ShouldAssumeUtcRatherThanTheLocalOffset()
    {
        // Act
        DateTimeOffset? result = "2024-01-15T10:30:00".TryParse<DateTimeOffset>();

        // Assert
        result.Should().Be(new DateTimeOffset(2024, 1, 15, 10, 30, 0, TimeSpan.Zero));
        result!.Value.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void TryParseDateTimeOffset_WhenTextIsUtc_ShouldHaveAZeroOffset()
    {
        // Act
        DateTimeOffset? result = "2024-01-15T10:30:00Z".TryParse<DateTimeOffset>();

        // Assert
        result.Should().Be(new DateTimeOffset(2024, 1, 15, 10, 30, 0, TimeSpan.Zero));
        result!.Value.Offset.Should().Be(TimeSpan.Zero);
    }

    [Theory]
    [InlineData("01:30:00", 0, 1, 30, 0)]
    [InlineData("2.03:04:05", 2, 3, 4, 5)]
    public void TryParseTimeSpan_WhenTextIsATimeSpan_ShouldReturnTheValue(
        string text,
        int days,
        int hours,
        int minutes,
        int seconds)
    {
        // Act
        TimeSpan? result = text.TryParse<TimeSpan>();

        // Assert
        result.Should().Be(new TimeSpan(days, hours, minutes, seconds));
    }

    [Fact]
    public void TryParseTimeSpan_WhenTextIsNotATimeSpan_ShouldReturnNull()
    {
        // Act
        TimeSpan? result = "1h30m".TryParse<TimeSpan>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseChar_WhenTextIsOneCharacter_ShouldReturnIt()
    {
        // Act
        char? result = " x ".TryParse<char>();

        // Assert
        result.Should().Be('x');
    }

    [Fact]
    public void TryParseChar_WhenTextHasSeveralCharacters_ShouldReturnNull()
    {
        // Act
        char? result = "xy".TryParse<char>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("Monday", DayOfWeek.Monday)]
    [InlineData("friday", DayOfWeek.Friday)]
    [InlineData("SUNDAY", DayOfWeek.Sunday)]
    [InlineData(" Tuesday ", DayOfWeek.Tuesday)]
    [InlineData("3", DayOfWeek.Wednesday)]
    public void TryParseEnum_WhenTextIsANameOrNumber_ShouldReturnTheMember(string text, DayOfWeek expected)
    {
        // Act
        DayOfWeek? result = text.TryParse<DayOfWeek>();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("Monday, Tuesday")]
    [InlineData("Sunday,Monday")]
    [InlineData("1,2")]
    [InlineData("Monday,")]
    public void TryParseEnum_WhenEnumIsNotFlagsAndTextHasSeveralValues_ShouldReturnNull(string text)
    {
        // Act
        DayOfWeek? result = text.TryParse<DayOfWeek>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseEnum_WhenNameIsUnknown_ShouldReturnNull()
    {
        // Act
        DayOfWeek? result = "Funday".TryParse<DayOfWeek>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseUShort_WhenTextIsInRange_ShouldReturnTheValue()
    {
        // Act
        ushort? result = "65535".TryParse<ushort>();

        // Assert
        result.Should().Be(ushort.MaxValue);
    }

    [Fact]
    public void TryParseUInt_WhenTextIsNegative_ShouldReturnNull()
    {
        // Act
        uint? result = "-1".TryParse<uint>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseULong_WhenTextIsTheMaximum_ShouldReturnTheValue()
    {
        // Act
        ulong? result = "18446744073709551615".TryParse<ulong>();

        // Assert
        result.Should().Be(ulong.MaxValue);
    }

    [Fact]
    public void TryParseSByte_WhenTextIsNegative_ShouldReturnTheValue()
    {
        // Act
        sbyte? result = "-5".TryParse<sbyte>();

        // Assert
        result.Should().Be((sbyte)-5);
    }

    [Theory]
    [InlineData("128")]
    [InlineData("abc")]
    public void TryParseSByte_WhenTextIsInvalidOrOverflows_ShouldReturnNull(string text)
    {
        // Act
        sbyte? result = text.TryParse<sbyte>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("0x1F")]
    [InlineData("1F")]
    [InlineData("1,000")]
    [InlineData("5-")]
    public void TryParseUInt_WhenTextIsNotADecimalInteger_ShouldReturnNullLikeInt(string text)
    {
        // Act
        uint? result = text.TryParse<uint>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("0x1F")]
    [InlineData("1,000")]
    public void TryParseUShort_WhenTextIsNotADecimalInteger_ShouldReturnNull(string text)
    {
        // Act
        ushort? result = text.TryParse<ushort>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("0x1F")]
    [InlineData("1,000")]
    public void TryParseULong_WhenTextIsNotADecimalInteger_ShouldReturnNull(string text)
    {
        // Act
        ulong? result = text.TryParse<ulong>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("0x1F")]
    [InlineData("5-")]
    public void TryParseSByte_WhenTextIsNotADecimalInteger_ShouldReturnNull(string text)
    {
        // Act
        sbyte? result = text.TryParse<sbyte>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData(" +31 ", 31u)]
    [InlineData("4294967295", uint.MaxValue)]
    public void TryParseUInt_WhenTextIsADecimalInteger_ShouldReturnTheValue(string text, uint expected)
    {
        // Act
        uint? result = text.TryParse<uint>();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void TryParse_WhenTypeHasNoStringConverter_ShouldReturnNull()
    {
        // Act
        KeyValuePair<int, int>? result = "1,2".TryParse<KeyValuePair<int, int>>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("31", "31")]
    [InlineData(" -31 ", "-31")]
    [InlineData("+170141183460469231731687303715884105727", "170141183460469231731687303715884105727")]
    public void TryParseInt128_WhenTextIsADecimalInteger_ShouldReturnTheValue(string text, string expected)
    {
        // Act
        Int128? result = text.TryParse<Int128>();

        // Assert
        result.Should().Be(Int128.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("0x1F")]
    [InlineData("#1F")]
    [InlineData("1F")]
    [InlineData("1,000")]
    [InlineData("1.5")]
    [InlineData("5-")]
    [InlineData("-")]
    [InlineData("170141183460469231731687303715884105728")]
    public void TryParseInt128_WhenTextIsNotAPlainDecimalInteger_ShouldReturnNull(string text)
    {
        // Act
        Int128? result = text.TryParse<Int128>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("0x1F")]
    [InlineData("#1F")]
    [InlineData("1,000")]
    [InlineData("-1")]
    public void TryParseUInt128_WhenTextIsNotAPlainDecimalInteger_ShouldReturnNull(string text)
    {
        // Act
        UInt128? result = text.TryParse<UInt128>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TryParseUInt128_WhenTextIsADecimalInteger_ShouldReturnTheValue()
    {
        // Act
        UInt128? result = "340282366920938463463374607431768211455".TryParse<UInt128>();

        // Assert
        result.Should().Be(UInt128.MaxValue);
    }

    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("-2", -2.0)]
    [InlineData("1e2", 100.0)]
    [InlineData(".5", 0.5)]
    public void TryParseHalf_WhenTextIsANumber_ShouldReturnTheValue(string text, double expected)
    {
        // Act
        Half? result = text.TryParse<Half>();

        // Assert
        result.Should().Be((Half)expected);
    }

    [Theory]
    [InlineData("1,5")]
    [InlineData("1,000.5")]
    [InlineData("0x1F")]
    [InlineData("1.2.3")]
    [InlineData("1e")]
    [InlineData(".")]
    public void TryParseHalf_WhenTextHasThousandsSeparatorsOrIsNotANumber_ShouldReturnNull(string text)
    {
        // Act
        Half? result = text.TryParse<Half>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("-NaN")]
    [InlineData("+NaN")]
    [InlineData("nan")]
    public void TryParseHalf_WhenTextIsANaNSymbolThatDoubleAccepts_ShouldReturnNaN(string text)
    {
        // Act
        Half? result = text.TryParse<Half>();

        // Assert
        result.Should().NotBeNull();
        Half.IsNaN(result.GetValueOrDefault()).Should().BeTrue();
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("-NaN")]
    [InlineData("+NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("+Infinity")]
    [InlineData("∞")]
    [InlineData("-∞")]
    [InlineData("+∞")]
    [InlineData("1e10")]
    [InlineData("-NaNx")]
    [InlineData("--NaN")]
    [InlineData("Inf")]
    public void TryParseHalf_WhenTextIsASpecialFloatToken_ShouldSucceedExactlyWhenDoubleDoes(string text)
    {
        // Arrange
        double? asDouble = text.TryParse<double>();
        Half? expected = asDouble.HasValue ? (Half)asDouble.GetValueOrDefault() : null;

        // Act
        Half? result = text.TryParse<Half>();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void TryParseHalf_WhenTextIsInfinity_ShouldReturnInfinity()
    {
        // Act
        Half? result = "-Infinity".TryParse<Half>();

        // Assert
        result.Should().Be(Half.NegativeInfinity);
    }

    [Theory]
    [InlineData("7", "7")]
    [InlineData("-123456789012345678901234567890", "-123456789012345678901234567890")]
    public void TryParseBigInteger_WhenTextIsADecimalInteger_ShouldReturnTheValue(string text, string expected)
    {
        // Act
        BigInteger? result = text.TryParse<BigInteger>();

        // Assert
        result.Should().Be(BigInteger.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("0x1F")]
    [InlineData("1,000")]
    [InlineData("1.5")]
    public void TryParseBigInteger_WhenTextIsNotAPlainDecimalInteger_ShouldReturnNull(string text)
    {
        // Act
        BigInteger? result = text.TryParse<BigInteger>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("7", 7L)]
    [InlineData("-7", -7L)]
    public void TryParseNativeInt_WhenTextIsADecimalInteger_ShouldReturnTheValue(string text, long expected)
    {
        // Act
        nint? result = text.TryParse<nint>();

        // Assert
        result.Should().Be((nint)expected);
    }

    [Theory]
    [InlineData("0x7")]
    [InlineData("1,000")]
    [InlineData("99999999999999999999")]
    public void TryParseNativeInt_WhenTextIsNotAPlainDecimalIntegerInRange_ShouldReturnNull(string text)
    {
        // Act
        nint? result = text.TryParse<nint>();

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("7", 7UL)]
    [InlineData("+42", 42UL)]
    public void TryParseNativeUInt_WhenTextIsADecimalInteger_ShouldReturnTheValue(string text, ulong expected)
    {
        // Act
        nuint? result = text.TryParse<nuint>();

        // Assert
        result.Should().Be((nuint)expected);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("0x7")]
    public void TryParseNativeUInt_WhenTextIsNotAPlainUnsignedInteger_ShouldReturnNull(string text)
    {
        // Act
        nuint? result = text.TryParse<nuint>();

        // Assert
        result.Should().BeNull();
    }
}
