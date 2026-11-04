using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Shared formatting rules for every ToQueryString overload, so they all encode the same way:
/// RFC 3986 percent-encoding, invariant culture, and ISO 8601 for dates.
/// </summary>
internal static class QueryStringFormatter
{
    private const string Iso8601RoundTripFormat = "o";
    private const string Iso8601DateFormat = "yyyy-MM-dd";

    // Trailing zero fractions are dropped, and the '.' too when the fraction is zero: 14:30:45, 14:30:45.123.
    private const string Iso8601TimeFormat = "HH:mm:ss.FFFFFFF";

#if !NET6_0_OR_GREATER
    private const string DateOnlyTypeName = "System.DateOnly";
    private const string TimeOnlyTypeName = "System.TimeOnly";
#endif

    public static string Pair(string key, object? value)
    {
        return $"{Escape(key)}={Escape(FormatValue(value))}";
    }

    /// <summary>
    /// One pair for a single value; one pair per item (skipping nulls) for a collection value.
    /// A collection item that is itself a collection (other than a string) throws, because a query string
    /// cannot express it and its <c>ToString()</c> would be noise such as <c>System.Int32[]</c>.
    /// </summary>
    /// <exception cref="ArgumentException">An item of a collection value is itself a collection.</exception>
    public static IEnumerable<string> Pairs(string key, object? value, string parameterName)
    {
        if (value is not IEnumerable items || value is string)
        {
            return new[] { Pair(key, value) };
        }

        List<string> pairs = new List<string>();
        foreach (object? item in items)
        {
            if (item is null)
            {
                continue;
            }

            if (item is IEnumerable and not string)
            {
                throw new ArgumentException(
                    $"The value of '{key}' contains a nested collection, which a query string cannot express. "
                    + "Flatten it, or use object.ToQueryString() for nested objects.",
                    parameterName);
            }

            pairs.Add(Pair(key, item));
        }

        return pairs;
    }

    public static string Escape(string? text)
    {
        return string.IsNullOrEmpty(text) ? string.Empty : Uri.EscapeDataString(text);
    }

    public static string FormatValue(object? value)
    {
        return value switch
        {
            null => string.Empty,
            string text => text,
            bool flag => flag ? "true" : "false",
            DateTime dateTime => dateTime.ToString(Iso8601RoundTripFormat, CultureInfo.InvariantCulture),
            DateTimeOffset dateTimeOffset =>
                dateTimeOffset.ToString(Iso8601RoundTripFormat, CultureInfo.InvariantCulture),
#if NET6_0_OR_GREATER
            DateOnly date => date.ToString(Iso8601DateFormat, CultureInfo.InvariantCulture),
            TimeOnly time => time.ToString(Iso8601TimeFormat, CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
#else
            IFormattable formattable =>
                formattable.ToString(GetNewerDateFormat(formattable.GetType()), CultureInfo.InvariantCulture),
#endif
            _ => value.ToString() ?? string.Empty,
        };
    }

#if !NET6_0_OR_GREATER
    // The netstandard2.1 build cannot name DateOnly / TimeOnly, but runs on .NET 6+ where they exist.
    private static string? GetNewerDateFormat(Type type)
    {
        return type.FullName switch
        {
            DateOnlyTypeName => Iso8601DateFormat,
            TimeOnlyTypeName => Iso8601TimeFormat,
            _ => null,
        };
    }
#endif
}
