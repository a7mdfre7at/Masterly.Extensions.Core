using System;
using System.Collections.Generic;
using System.Globalization;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Reads and writes human durations: "1d 2h 30m", "1.5 hours", "2 days, 3 hours and 5 minutes", "500ms".
/// </summary>
internal static class DurationText
{
    private const string AndWord = "and";
    private const string MinusWord = "minus";

    private static readonly Dictionary<string, long> TicksPerUnit = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase)
    {
        ["ms"] = TimeSpan.TicksPerMillisecond, ["msec"] = TimeSpan.TicksPerMillisecond,
        ["millisecond"] = TimeSpan.TicksPerMillisecond, ["milliseconds"] = TimeSpan.TicksPerMillisecond,
        ["s"] = TimeSpan.TicksPerSecond, ["sec"] = TimeSpan.TicksPerSecond, ["secs"] = TimeSpan.TicksPerSecond,
        ["second"] = TimeSpan.TicksPerSecond, ["seconds"] = TimeSpan.TicksPerSecond,
        ["m"] = TimeSpan.TicksPerMinute, ["min"] = TimeSpan.TicksPerMinute, ["mins"] = TimeSpan.TicksPerMinute,
        ["minute"] = TimeSpan.TicksPerMinute, ["minutes"] = TimeSpan.TicksPerMinute,
        ["h"] = TimeSpan.TicksPerHour, ["hr"] = TimeSpan.TicksPerHour, ["hrs"] = TimeSpan.TicksPerHour,
        ["hour"] = TimeSpan.TicksPerHour, ["hours"] = TimeSpan.TicksPerHour,
        ["d"] = TimeSpan.TicksPerDay, ["day"] = TimeSpan.TicksPerDay, ["days"] = TimeSpan.TicksPerDay,
        ["w"] = TimeSpan.TicksPerDay * 7, ["wk"] = TimeSpan.TicksPerDay * 7, ["wks"] = TimeSpan.TicksPerDay * 7,
        ["week"] = TimeSpan.TicksPerDay * 7, ["weeks"] = TimeSpan.TicksPerDay * 7,
    };

    private static readonly (long Ticks, string Singular, string Plural)[] DisplayUnits =
    {
        (TimeSpan.TicksPerDay, "day", "days"),
        (TimeSpan.TicksPerHour, "hour", "hours"),
        (TimeSpan.TicksPerMinute, "minute", "minutes"),
        (TimeSpan.TicksPerSecond, "second", "seconds"),
        (TimeSpan.TicksPerMillisecond, "millisecond", "milliseconds"),
    };

    public static TimeSpan Parse(string text)
    {
        string trimmed = text.Trim();
        int signLength = GetNegativeSignLength(trimmed);
        bool isNegative = signLength > 0;
        Cursor cursor = new Cursor(trimmed.Substring(signLength));
        double totalTicks = 0;
        int parts = 0;

        while (cursor.SkipSeparators())
        {
            double value = cursor.ReadNumber() ?? throw Invalid(text);
            string unit = cursor.ReadWord();
            totalTicks += value * (TicksPerUnit.TryGetValue(unit, out long ticks) ? ticks : throw Invalid(text));
            parts++;
        }

        if (parts == 0)
        {
            throw Invalid(text);
        }

        long rounded = (long)Math.Round(totalTicks);
        return TimeSpan.FromTicks(isNegative ? -rounded : rounded);
    }

    public static string Format(TimeSpan duration, int maxUnits)
    {
        // Computed as ulong so TimeSpan.MinValue has a magnitude too (Math.Abs would overflow).
        long ticksValue = duration.Ticks;
        ulong remaining = ticksValue < 0 ? (ulong)(-(ticksValue + 1)) + 1 : (ulong)ticksValue;
        List<string> parts = new List<string>();

        foreach ((long ticks, string singular, string plural) in DisplayUnits)
        {
            ulong count = remaining / (ulong)ticks;
            remaining %= (ulong)ticks;
            if (count > 0 && parts.Count < maxUnits)
            {
                parts.Add($"{count.ToString(CultureInfo.InvariantCulture)} {(count == 1 ? singular : plural)}");
            }
        }

        string text = parts.Count == 0 ? "0 seconds" : string.Join(", ", parts);
        return duration < TimeSpan.Zero && parts.Count > 0 ? $"{MinusWord} {text}" : text;
    }

    // Accepts "-5m" and "minus 5 minutes" (what Format writes for negative durations).
    private static int GetNegativeSignLength(string text)
    {
        if (text.StartsWith("-", StringComparison.Ordinal))
        {
            return 1;
        }

        bool startsWithMinus = text.StartsWith(MinusWord, StringComparison.OrdinalIgnoreCase)
            && text.Length > MinusWord.Length
            && char.IsWhiteSpace(text[MinusWord.Length]);

        return startsWithMinus ? MinusWord.Length : 0;
    }

    private static FormatException Invalid(string text)
    {
        return new FormatException(
            $"'{text}' is not a duration. Use forms like \"1d 2h 30m\", \"90s\" or \"1.5 hours\".");
    }

    private sealed class Cursor
    {
        private readonly string _text;
        private int _position;

        public Cursor(string text)
        {
            _text = text;
        }

        /// <summary>Skips spaces, commas and the word "and"; returns whether anything is left.</summary>
        public bool SkipSeparators()
        {
            while (_position < _text.Length)
            {
                if (char.IsWhiteSpace(_text[_position]) || _text[_position] == ',')
                {
                    _position++;
                }
                else if (string.Compare(_text, _position, AndWord, 0, AndWord.Length, StringComparison.OrdinalIgnoreCase) == 0
                    && (_position + AndWord.Length == _text.Length || !char.IsLetter(_text[_position + AndWord.Length])))
                {
                    _position += AndWord.Length;
                }
                else
                {
                    return true;
                }
            }

            return false;
        }

        public double? ReadNumber()
        {
            int start = _position;
            while (_position < _text.Length && (char.IsDigit(_text[_position]) || _text[_position] == '.'))
            {
                _position++;
            }

            string number = _text.Substring(start, _position - start);
            return double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value)
                ? value
                : null;
        }

        public string ReadWord()
        {
            while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
            {
                _position++;
            }

            int start = _position;
            while (_position < _text.Length && char.IsLetter(_text[_position]))
            {
                _position++;
            }

            return _text.Substring(start, _position - start);
        }
    }
}
