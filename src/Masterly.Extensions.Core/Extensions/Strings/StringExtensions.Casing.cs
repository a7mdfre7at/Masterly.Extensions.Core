using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Masterly.Extensions.Core.Internal;

namespace System;

/// <remarks>
/// Every case conversion is built on <see cref="SplitWords(string)"/>, so they all agree on where words start:
/// at separators (space, '_', '-', '.', ...), at a lower-to-upper change ("myValue"), at the end of an
/// acronym ("HTTPResponse" → "HTTP", "Response") and at an upper-case letter after a digit ("v2Beta").
/// </remarks>
public static partial class StringExtensions
{
    /// <summary>
    /// Splits PascalCase, camelCase, snake_case, kebab-case or plain text into its words.
    /// </summary>
    /// <example><c>"getHTTPResponse_v2".SplitWords()</c> returns <c>["get", "HTTP", "Response", "v2"]</c>.</example>
    /// <param name="str">The text to split.</param>
    /// <returns>The words, without separators.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string[] SplitWords(this string str)
    {
        Check.NotNull(str);

        List<string> words = new List<string>();
        int wordStart = -1;

        for (int i = 0; i < str.Length; i++)
        {
            if (!char.IsLetterOrDigit(str[i]))
            {
                if (wordStart >= 0)
                {
                    words.Add(str.Substring(wordStart, i - wordStart));
                    wordStart = -1;
                }

                continue;
            }

            if (wordStart < 0)
            {
                wordStart = i;
            }
            else if (StartsNewWord(str, i))
            {
                words.Add(str.Substring(wordStart, i - wordStart));
                wordStart = i;
            }
        }

        if (wordStart >= 0)
        {
            words.Add(str.Substring(wordStart));
        }

        return words.ToArray();
    }

    /// <summary>
    /// Converts text to camelCase. Example: "HTTP response code" → "httpResponseCode".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The camelCase text.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToCamelCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, string.Empty, (word, index, culture) => index == 0
            ? word.ToLower(culture)
            : Capitalize(word, culture));
    }

    /// <summary>
    /// Converts text to camelCase.
    /// </summary>
    /// <param name="str">The text.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <param name="handleAbbreviations">Ignored: acronyms are always handled now.</param>
    /// <returns>The camelCase text.</returns>
    [Obsolete("Acronyms are always handled now. Use ToCamelCase(useCurrentCulture) instead.")]
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToCamelCase(this string? str, bool useCurrentCulture, bool handleAbbreviations)
    {
        return str.ToCamelCase(useCurrentCulture);
    }

    /// <summary>
    /// Converts text to PascalCase. Example: "http_response code" → "HttpResponseCode".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The PascalCase text.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToPascalCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, string.Empty, (word, _, culture) => Capitalize(word, culture));
    }

    /// <summary>
    /// Converts text to kebab-case. Example: "HTMLParser" → "html-parser".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The kebab-case text.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToKebabCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, "-", (word, _, culture) => word.ToLower(culture));
    }

    /// <summary>
    /// Converts text to snake_case. Example: "ThisIsSampleSentence" → "this_is_sample_sentence".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The snake_case text.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToSnakeCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, "_", (word, _, culture) => word.ToLower(culture));
    }

    /// <summary>
    /// Converts text to CONSTANT_CASE (screaming snake case). Example: "maxRetryCount" → "MAX_RETRY_COUNT".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The CONSTANT_CASE text.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToConstantCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, "_", (word, _, culture) => word.ToUpper(culture));
    }

    /// <summary>
    /// Converts text to Train-Case, as used by HTTP headers. Example: "contentType" → "Content-Type".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The Train-Case text.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToTrainCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, "-", (word, _, culture) => Capitalize(word, culture));
    }

    /// <summary>
    /// Converts text to a sentence. Example: "ThisIsSampleSentence" → "This is sample sentence".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The sentence.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToSentenceCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, " ", (word, index, culture) => index == 0
            ? Capitalize(word, culture)
            : word.ToLower(culture));
    }

    /// <summary>
    /// Converts text to Title Case. Example: "user_first_name" → "User First Name".
    /// </summary>
    /// <param name="str">The text. <c>null</c> or white space is returned as is.</param>
    /// <param name="useCurrentCulture"><c>true</c> to use the current culture; otherwise the invariant culture.</param>
    /// <returns>The Title Case text.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? ToTitleCase(this string? str, bool useCurrentCulture = false)
    {
        return ConvertCase(str, useCurrentCulture, " ", (word, _, culture) => Capitalize(word, culture));
    }

    /// <summary>
    /// Upper-cases the first character (invariant culture) and leaves the rest unchanged.
    /// </summary>
    /// <param name="input">The text.</param>
    /// <returns>The text with an upper-case first character. Empty input is returned as is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="input"/> is <c>null</c>.</exception>
    public static string FirstCharToUpper(this string input)
    {
        Check.NotNull(input);

        if (input.Length == 0)
        {
            return input;
        }

        return $"{char.ToUpperInvariant(input[0])}{input.Substring(1)}";
    }

    private static bool StartsNewWord(string str, int index)
    {
        char current = str[index];
        if (!char.IsUpper(current))
        {
            return false;
        }

        char previous = str[index - 1];
        if (char.IsLower(previous) || char.IsDigit(previous))
        {
            return true;
        }

        bool nextIsLower = index + 1 < str.Length && char.IsLower(str[index + 1]);
        return char.IsUpper(previous) && nextIsLower;
    }

    private static string? ConvertCase(
        string? str,
        bool useCurrentCulture,
        string separator,
        Func<string, int, CultureInfo, string> transformWord)
    {
        if (string.IsNullOrWhiteSpace(str))
        {
            return str;
        }

        CultureInfo culture = useCurrentCulture ? CultureInfo.CurrentCulture : CultureInfo.InvariantCulture;
        string[] words = str.SplitWords();

        for (int i = 0; i < words.Length; i++)
        {
            words[i] = transformWord(words[i], i, culture);
        }

        return string.Join(separator, words);
    }

    private static string Capitalize(string word, CultureInfo culture)
    {
        return $"{char.ToUpper(word[0], culture)}{word.Substring(1).ToLower(culture)}";
    }
}
