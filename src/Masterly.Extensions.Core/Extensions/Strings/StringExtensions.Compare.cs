using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const string DefaultEllipsis = "...";

    // Allows every BMP letter (Arabic, accented Latin, ...) but, unlike UnsafeRelaxedJsonEscaping, still escapes
    // HTML-sensitive characters, so the output is safe to embed in a page.
    private static readonly JavaScriptEncoder ReadableJsonEncoder = JavaScriptEncoder.Create(UnicodeRanges.All);

    private static readonly JsonWriterOptions IndentedWriterOptions = new JsonWriterOptions
    {
        Indented = true,
        Encoder = ReadableJsonEncoder,
    };

    private static readonly JsonWriterOptions CompactWriterOptions = new JsonWriterOptions
    {
        Indented = false,
        Encoder = ReadableJsonEncoder,
    };

    /// <summary>
    /// Compares two texts line by line and shows the differences like <c>git diff</c>: removed lines start with
    /// "- ", added lines with "+ ", unchanged lines with two spaces. Line endings are normalized first, and an empty
    /// text has no lines (so diffing against "" shows every line as added or removed). Line content is kept exactly,
    /// trailing white space included, so a change in trailing white space shows up; an empty line is written as just
    /// its marker ("-" or "+"), or as an empty line when unchanged.
    /// </summary>
    /// <example>
    /// <code>
    /// oldConfig.DiffLines(newConfig)
    /// //   name: api
    /// // - port: 80
    /// // + port: 8080
    /// </code>
    /// </example>
    /// <param name="oldText">The original text.</param>
    /// <param name="newText">The changed text.</param>
    /// <returns>Every line of both texts, marked, with <see cref="Environment.NewLine"/> between lines.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="oldText"/> or <paramref name="newText"/> is <c>null</c>.</exception>
    public static string DiffLines(this string oldText, string newText)
    {
        Check.NotNull(oldText);
        Check.NotNull(newText);

        List<(char Kind, string Line)> diff = LineDiff.Compute(ToDiffLines(oldText), ToDiffLines(newText));
        return string.Join(Environment.NewLine, diff.Select(entry => FormatDiffLine(entry.Kind, entry.Line)));
    }

    /// <summary>
    /// Re-formats JSON with indentation for reading.
    /// </summary>
    /// <remarks>
    /// Letters of every language (Arabic, accented Latin, ...) are written as is. HTML-sensitive characters
    /// (<c>&lt; &gt; &amp; ' " + `</c>) are always escaped as <c>\uXXXX</c>, so the output is safe to embed in HTML;
    /// emoji and other characters outside the Basic Multilingual Plane are written as <c>\uXXXX</c> surrogate pairs.
    /// </remarks>
    /// <param name="json">The JSON text.</param>
    /// <returns>The indented JSON.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <c>null</c>.</exception>
    /// <exception cref="JsonException">
    /// The text is not valid JSON, contains an unpaired surrogate, or has an escaped unpaired surrogate
    /// (such as <c>"\ud800"</c>) that cannot be written as UTF-8.
    /// </exception>
    public static string PrettyJson(this string json)
    {
        return RewriteJson(json, IndentedWriterOptions);
    }

    /// <summary>
    /// Removes all insignificant white space from JSON, for storage or transport.
    /// </summary>
    /// <remarks>
    /// Letters of every language (Arabic, accented Latin, ...) are written as is. HTML-sensitive characters
    /// (<c>&lt; &gt; &amp; ' " + `</c>) are always escaped as <c>\uXXXX</c>, so the output is safe to embed in HTML;
    /// emoji and other characters outside the Basic Multilingual Plane are written as <c>\uXXXX</c> surrogate pairs.
    /// </remarks>
    /// <param name="json">The JSON text.</param>
    /// <returns>The compact JSON.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <c>null</c>.</exception>
    /// <exception cref="JsonException">
    /// The text is not valid JSON, contains an unpaired surrogate, or has an escaped unpaired surrogate
    /// (such as <c>"\ud800"</c>) that cannot be written as UTF-8.
    /// </exception>
    public static string MinifyJson(this string json)
    {
        return RewriteJson(json, CompactWriterOptions);
    }

    /// <summary>
    /// Keeps the first <paramref name="maxWords"/> words and adds "..." when text was cut — for previews and cards.
    /// Never cuts inside a word.
    /// </summary>
    /// <example><c>review.TruncateWords(5)</c> → <c>"The food was great and..."</c></example>
    /// <param name="text">The text.</param>
    /// <param name="maxWords">The maximum number of words to keep. Must be at least 1.</param>
    /// <returns>The text, cut after <paramref name="maxWords"/> words if it was longer.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxWords"/> is below 1.</exception>
    public static string TruncateWords(this string text, int maxWords)
    {
        Check.NotNull(text);
        Check.Positive(maxWords);

        int wordsSeen = 0;
        bool inWord = false;
        for (int i = 0; i < text.Length; i++)
        {
            bool isSpace = char.IsWhiteSpace(text[i]);
            if (!isSpace && !inWord && ++wordsSeen > maxWords)
            {
                return $"{text.Substring(0, i).TrimEnd()}{DefaultEllipsis}";
            }

            inWord = !isSpace;
        }

        return text;
    }

    /// <summary>
    /// Wraps every occurrence of <paramref name="term"/> (case-insensitive) in <paramref name="before"/> and
    /// <paramref name="after"/> — for search results. By default the text and term are HTML-encoded first, so the
    /// result is safe to render as HTML; only your markers are markup.
    /// </summary>
    /// <example><c>snippet.Highlight(query, "&lt;mark&gt;", "&lt;/mark&gt;")</c></example>
    /// <param name="text">The text to search in.</param>
    /// <param name="term">The term to highlight. Empty highlights nothing.</param>
    /// <param name="before">Inserted before each match, such as "&lt;mark&gt;".</param>
    /// <param name="after">Inserted after each match, such as "&lt;/mark&gt;".</param>
    /// <param name="htmlEncode"><c>true</c> to HTML-encode the text (for HTML output); <c>false</c> for plain text.</param>
    /// <returns>The text with matches wrapped.</returns>
    /// <exception cref="ArgumentNullException">Any string argument is <c>null</c>.</exception>
    public static string Highlight(this string text, string term, string before, string after, bool htmlEncode = true)
    {
        Check.NotNull(text);
        Check.NotNull(term);
        Check.NotNull(before);
        Check.NotNull(after);

        // Matches are found in the raw text and each piece is encoded separately, so a term can never match
        // inside an HTML entity such as "&amp;".
        Func<string, string> encode = htmlEncode ? piece => WebUtility.HtmlEncode(piece) : piece => piece;
        if (term.Length == 0)
        {
            return encode(text);
        }

        StringBuilder result = new StringBuilder(text.Length);
        int position = 0;
        int match;
        while ((match = text.IndexOf(term, position, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            result.Append(encode(text.Substring(position, match - position)))
                .Append(before)
                .Append(encode(text.Substring(match, term.Length)))
                .Append(after);
            position = match + term.Length;
        }

        return result.Append(encode(text.Substring(position))).ToString();
    }

    private static string[] ToDiffLines(string text)
    {
        return text.Length == 0 ? Array.Empty<string>() : text.SplitToLines();
    }

    private static string FormatDiffLine(char kind, string line)
    {
        if (line.Length > 0)
        {
            return $"{kind} {line}";
        }

        return kind == LineDiff.Unchanged ? string.Empty : kind.ToString();
    }

    private static string RewriteJson(string json, JsonWriterOptions options)
    {
        Check.NotNull(json);

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            using MemoryStream output = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(output, options))
            {
                document.WriteTo(writer);
            }

            return Encoding.UTF8.GetString(output.ToArray());
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            // Parse throws ArgumentException for raw text with an unpaired surrogate; writing an escaped unpaired
            // surrogate ("\ud800") throws ArgumentException or InvalidOperationException, depending on the runtime.
            // Every encoder (Default included) fails the same way, so report it as the documented JsonException.
            throw new JsonException(
                "The JSON contains an unpaired surrogate, which cannot be written as UTF-8.",
                exception);
        }
    }
}
