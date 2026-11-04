using System;
using System.Globalization;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Shared formatting rules for every ToQueryString overload, so they all encode the same way:
/// RFC 3986 percent-encoding, invariant culture, and ISO 8601 for dates.
/// </summary>
internal static class QueryStringFormatter
{
    private const string Iso8601RoundTripFormat = "o";

    public static string Pair(string key, object? value)
    {
        return $"{Escape(key)}={Escape(FormatValue(value))}";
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
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty,
        };
    }
}
