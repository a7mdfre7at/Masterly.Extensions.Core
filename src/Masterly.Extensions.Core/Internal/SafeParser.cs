using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Parses text into value types without throwing. Common types use their own TryParse (fast, no exceptions);
/// other types fall back to their <see cref="TypeConverter"/>. Always uses the invariant culture.
/// </summary>
internal static class SafeParser
{
    private delegate bool TryParseFunc(string text, out object? value);

    // Every integer type gets the same rules: optional sign, no hex, no thousands separators.
    private const NumberStyles IntegerStyle = NumberStyles.Integer;
    // No thousands separators: "1,5" from a user who writes decimal commas must fail, not silently become 15.
    private const NumberStyles FloatStyle = NumberStyles.Float;
    // A leading sign and a decimal point only: no trailing sign ("5-"), thousands separators or exponent.
    private const NumberStyles DecimalStyle = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
        | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
    private const char EnumNameSeparator = ',';
#if !NET7_0_OR_GREATER
    private const string Int128TypeName = "System.Int128";
    private const string UInt128TypeName = "System.UInt128";
    private const string HalfTypeName = "System.Half";
#endif
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private static readonly Dictionary<Type, TryParseFunc> Parsers = new Dictionary<Type, TryParseFunc>
    {
        [typeof(int)] = Wrap((string s, out int v) => int.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(long)] = Wrap((string s, out long v) => long.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(short)] = Wrap((string s, out short v) => short.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(byte)] = Wrap((string s, out byte v) => byte.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(sbyte)] = Wrap((string s, out sbyte v) => sbyte.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(ushort)] = Wrap((string s, out ushort v) => ushort.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(uint)] = Wrap((string s, out uint v) => uint.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(ulong)] = Wrap((string s, out ulong v) => ulong.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(BigInteger)] = Wrap(
            (string s, out BigInteger v) => BigInteger.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(IntPtr)] = Wrap<IntPtr>(TryParseNativeInt),
        [typeof(UIntPtr)] = Wrap<UIntPtr>(TryParseNativeUInt),
#if NET7_0_OR_GREATER
        [typeof(Int128)] = Wrap((string s, out Int128 v) => Int128.TryParse(s, IntegerStyle, Invariant, out v)),
        [typeof(UInt128)] = Wrap((string s, out UInt128 v) => UInt128.TryParse(s, IntegerStyle, Invariant, out v)),
#endif
#if NET5_0_OR_GREATER
        [typeof(Half)] = Wrap((string s, out Half v) => Half.TryParse(s, FloatStyle, Invariant, out v)),
#endif
        [typeof(double)] = Wrap((string s, out double v) => double.TryParse(s, FloatStyle, Invariant, out v)),
        [typeof(float)] = Wrap((string s, out float v) => float.TryParse(s, FloatStyle, Invariant, out v)),
        [typeof(decimal)] = Wrap((string s, out decimal v) => decimal.TryParse(s, DecimalStyle, Invariant, out v)),
        [typeof(bool)] = Wrap((string s, out bool v) => bool.TryParse(s, out v)),
        [typeof(Guid)] = Wrap((string s, out Guid v) => Guid.TryParse(s, out v)),
        [typeof(char)] = Wrap((string s, out char v) => char.TryParse(s, out v)),
        [typeof(TimeSpan)] = Wrap((string s, out TimeSpan v) => TimeSpan.TryParse(s, Invariant, out v)),
        // Never depends on the machine's time zone: text with an offset or 'Z' becomes UTC (Kind Utc) directly,
        // without a detour through local time; text without one stays as written (Kind Unspecified).
        [typeof(DateTime)] = Wrap(
            (string s, out DateTime v) => DateTime.TryParse(s, Invariant, DateTimeStyles.AdjustToUniversal, out v)),
        // Text without an offset is read as UTC (+00:00), not as the machine's local offset.
        [typeof(DateTimeOffset)] = Wrap(
            (string s, out DateTimeOffset v) =>
                DateTimeOffset.TryParse(s, Invariant, DateTimeStyles.AssumeUniversal, out v)),
    };

    private delegate bool TypedTryParse<T>(string text, out T value);

    public static T? TryParse<T>(string? text)
        where T : struct
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string trimmed = text.Trim();
        Type type = typeof(T);

        if (type.IsEnum)
        {
            return TryParseEnum<T>(type, trimmed);
        }

        if (Parsers.TryGetValue(type, out TryParseFunc? parser))
        {
            return parser(trimmed, out object? parsed) ? (T?)parsed : null;
        }

#if !NET7_0_OR_GREATER
        if (BreaksNumberRules(type, trimmed))
        {
            return null;
        }
#endif

        return TryConvert<T>(trimmed);
    }

    private static bool TryParseNativeInt(string text, out IntPtr value)
    {
#if NET5_0_OR_GREATER
        return IntPtr.TryParse(text, IntegerStyle, Invariant, out value);
#else
        // IntPtr has no TryParse before .NET 5: parse a long and check that it fits the process's pointer size.
        bool fits = long.TryParse(text, IntegerStyle, Invariant, out long parsed)
            && (IntPtr.Size == sizeof(long) || (parsed >= int.MinValue && parsed <= int.MaxValue));
        value = fits ? new IntPtr(parsed) : IntPtr.Zero;
        return fits;
#endif
    }

    private static bool TryParseNativeUInt(string text, out UIntPtr value)
    {
#if NET5_0_OR_GREATER
        return UIntPtr.TryParse(text, IntegerStyle, Invariant, out value);
#else
        // UIntPtr has no TryParse before .NET 5: parse a ulong and check that it fits the process's pointer size.
        bool fits = ulong.TryParse(text, IntegerStyle, Invariant, out ulong parsed)
            && (UIntPtr.Size == sizeof(ulong) || parsed <= uint.MaxValue);
        value = fits ? new UIntPtr(parsed) : UIntPtr.Zero;
        return fits;
#endif
    }

#if !NET7_0_OR_GREATER
    // This build cannot reference Int128, UInt128 or Half, so on a runtime that has them they reach their
    // TypeConverter, which also accepts hex ("0x1F", "#1F") and thousands separators ("1,5"). Checking the text
    // first holds them to the same rules as every other number, so both builds give the same results.
    private static bool BreaksNumberRules(Type type, string text)
    {
        switch (type.FullName)
        {
            case Int128TypeName:
            case UInt128TypeName:
                return !IsPlainInteger(text);
            case HalfTypeName:
                // Half follows double's rules exactly: whatever double accepts (including "-NaN", "+NaN", "∞" and
                // overflow to infinity) Half accepts, and nothing else.
                return !double.TryParse(text, FloatStyle, Invariant, out double _);
            default:
                return false;
        }
    }

    // An optional leading sign, then decimal digits only.
    private static bool IsPlainInteger(string text)
    {
        int index = SkipSign(text, 0);
        int end = SkipDigits(text, index);
        return end > index && end == text.Length;
    }

    private static int SkipSign(string text, int index)
    {
        return index < text.Length && (text[index] == '+' || text[index] == '-') ? index + 1 : index;
    }

    private static int SkipDigits(string text, int index)
    {
        while (index < text.Length && text[index] >= '0' && text[index] <= '9')
        {
            index++;
        }

        return index;
    }
#endif

    // Undefined numbers such as "42" for DayOfWeek are rejected; [Flags] enums accept any combination of members.
    // A non-[Flags] enum takes exactly one name or number: Enum.TryParse would OR "Monday, Tuesday" into Wednesday.
    private static T? TryParseEnum<T>(Type enumType, string text)
        where T : struct
    {
        bool isFlags = enumType.IsDefined(typeof(FlagsAttribute), inherit: false);
        if (!isFlags && text.IndexOf(EnumNameSeparator) >= 0)
        {
            return null;
        }

        if (!Enum.TryParse(enumType, text, ignoreCase: true, out object? value) || value is null)
        {
            return null;
        }

        bool isAcceptable = Enum.IsDefined(enumType, value) || (isFlags && IsCombinationOfMembers(enumType, value));
        return isAcceptable ? (T)value : null;
    }

    private static bool IsCombinationOfMembers(Type enumType, object value)
    {
        // A valid combination formats as member names; an unknown bit formats as a number.
        string formatted = Enum.Format(enumType, value, "G");
        return formatted.Length > 0 && !char.IsDigit(formatted[0]) && formatted[0] != '-';
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:TypeDescriptor.GetConverter requires unreferenced code",
        Justification = "Only reached for types without a built-in parser. If the converter was trimmed away, "
            + "GetConverter returns the base TypeConverter and this method returns null.")]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2087:Type argument requires annotated members",
        Justification = "Same as IL2026: a trimmed converter degrades to a null result.")]
    private static T? TryConvert<T>(string text)
        where T : struct
    {
        TypeConverter converter = TypeDescriptor.GetConverter(typeof(T));
        if (!converter.CanConvertFrom(typeof(string)))
        {
            return null;
        }

        try
        {
            return (T?)converter.ConvertFromInvariantString(text);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or NotSupportedException
            || exception.InnerException is FormatException or OverflowException)
        {
            // Expected for unparsable text: a Try method reports failure as null.
            return null;
        }
    }

    private static TryParseFunc Wrap<T>(TypedTryParse<T> tryParse)
    {
        return (string text, out object? value) =>
        {
            bool success = tryParse(text, out T typed);
            value = success ? typed : null;
            return success;
        };
    }
}
