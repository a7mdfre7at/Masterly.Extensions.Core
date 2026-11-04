using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const int ByteMultiplier = 1024;

    private static readonly Dictionary<string, int> BytePowers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        [string.Empty] = 0, ["b"] = 0, ["byte"] = 0, ["bytes"] = 0,
        ["kb"] = 1, ["kib"] = 1, ["k"] = 1,
        ["mb"] = 2, ["mib"] = 2, ["m"] = 2,
        ["gb"] = 3, ["gib"] = 3, ["g"] = 3,
        ["tb"] = 4, ["tib"] = 4, ["t"] = 4,
        ["pb"] = 5, ["pib"] = 5,
        ["eb"] = 6, ["eib"] = 6,
    };

    /// <summary>
    /// Parses a human duration: "1d 2h 30m", "90s", "500ms", "1.5 hours", "2 weeks",
    /// "1 day, 2 hours and 30 minutes", "-5m". Units: ms, s, m, h, d, w and their long forms.
    /// Reads the output of <c>TimeSpan.ToHumanString()</c> back.
    /// </summary>
    /// <example><c>"1d 2h 30m".ToTimeSpan()</c> returns <c>1.02:30:00</c>.</example>
    /// <param name="text">The duration text.</param>
    /// <returns>The duration.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a duration.</exception>
    public static TimeSpan ToTimeSpan(this string text)
    {
        Check.NotNull(text);

        return DurationText.Parse(text);
    }

    /// <summary>
    /// Parses a human size such as "10 MB", "1.5GB", "512 bytes" or "4 KiB" into bytes, using 1024-based units
    /// (the reverse of <c>ToFileSize()</c>). A number without a unit is bytes.
    /// </summary>
    /// <example><c>"10 MB".ToByteCount()</c> returns <c>10485760</c>.</example>
    /// <param name="text">The size text. Case-insensitive; the decimal separator is '.'.</param>
    /// <returns>The number of bytes, rounded to a whole byte.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a size.</exception>
    /// <exception cref="OverflowException">The size does not fit in a <see cref="long"/>.</exception>
    public static long ToByteCount(this string text)
    {
        Check.NotNull(text);

        Match match = TextPatterns.MatchByteSize(text);
        if (!match.Success || !BytePowers.TryGetValue(match.Groups["unit"].Value, out int power))
        {
            throw new FormatException($"'{text}' is not a size. Use forms like \"10 MB\", \"1.5GB\" or \"512 bytes\".");
        }

        decimal value = decimal.Parse(match.Groups["value"].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        for (int i = 0; i < power; i++)
        {
            value *= ByteMultiplier;
        }

        return checked((long)Math.Round(value));
    }

    /// <summary>
    /// Reads values out of text using a template — the reverse of <c>FormatWith</c>.
    /// </summary>
    /// <example>
    /// <c>"/users/7/orders/99".ExtractWith("/users/{id}/orders/{orderId}")</c> returns
    /// <c>{ ["id"] = "7", ["orderId"] = "99" }</c>.
    /// </example>
    /// <param name="text">The text to read.</param>
    /// <param name="template">The template. Placeholders are <c>{name}</c> (letters, digits, '_'); the rest must match exactly.</param>
    /// <returns>The values by placeholder name, or <c>null</c> when the text does not fit the template.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> or <paramref name="template"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The template has an unclosed, invalid or repeated placeholder.</exception>
    public static IReadOnlyDictionary<string, string>? ExtractWith(this string text, string template)
    {
        Check.NotNull(text);
        Check.NotNull(template);

        Regex pattern = TextPatterns.BuildTemplateRegex(template);
        Match match = pattern.Match(text);
        if (!match.Success)
        {
            return null;
        }

        Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in pattern.GetGroupNames())
        {
            if (!int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int _))
            {
                values[name] = match.Groups[name].Value;
            }
        }

        return values;
    }

    /// <summary>
    /// Finds every e-mail address in free text, in order of appearance.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The addresses found. Empty when there are none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static IReadOnlyList<string> ExtractEmails(this string text)
    {
        Check.NotNull(text);

        return TextPatterns.ExtractEmails(text);
    }

    /// <summary>
    /// Finds every http and https URL in free text, in order of appearance. Trailing sentence punctuation
    /// ("see https://example.com.") is not part of the URL.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The URLs found. Empty when there are none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static IReadOnlyList<string> ExtractUrls(this string text)
    {
        Check.NotNull(text);

        return TextPatterns.ExtractUrls(text);
    }
}
