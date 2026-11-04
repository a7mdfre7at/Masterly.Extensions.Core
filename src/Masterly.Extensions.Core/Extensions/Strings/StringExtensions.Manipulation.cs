using System.Diagnostics.CodeAnalysis;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtentions
{
    private const string DefaultTruncationPostfix = "...";
    private const char DefaultMaskChar = '*';
    private static readonly string[] LineSeparators = { "\r\n", "\r", "\n" };

    /// <summary>
    /// Adds <paramref name="c"/> to the end of the string if it does not already end with it.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="c">The character that must end the string.</param>
    /// <param name="comparisonType">How to compare the last character.</param>
    /// <returns>The string, ending with <paramref name="c"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string EnsureEndsWith(
        this string str,
        char c,
        StringComparison comparisonType = StringComparison.Ordinal)
    {
        Check.NotNull(str);

        return str.EndsWith(c.ToString(), comparisonType) ? str : $"{str}{c}";
    }

    /// <summary>
    /// Adds <paramref name="c"/> to the start of the string if it does not already start with it.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="c">The character that must start the string.</param>
    /// <param name="comparisonType">How to compare the first character.</param>
    /// <returns>The string, starting with <paramref name="c"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string EnsureStartsWith(
        this string str,
        char c,
        StringComparison comparisonType = StringComparison.Ordinal)
    {
        Check.NotNull(str);

        return str.StartsWith(c.ToString(), comparisonType) ? str : $"{c}{str}";
    }

    /// <summary>
    /// Gets the first <paramref name="len"/> characters of the string.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="len">How many characters to take, from 0 to the string's length.</param>
    /// <returns>The leading substring.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="len"/> is negative or longer than the string.</exception>
    public static string Left(this string str, int len)
    {
        Check.NotNull(str);
        Check.InRange(len, 0, str.Length);

        return str.Substring(0, len);
    }

    /// <summary>
    /// Gets the last <paramref name="len"/> characters of the string.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="len">How many characters to take, from 0 to the string's length.</param>
    /// <returns>The trailing substring.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="len"/> is negative or longer than the string.</exception>
    public static string Right(this string str, int len)
    {
        Check.NotNull(str);
        Check.InRange(len, 0, str.Length);

        return str.Substring(str.Length - len, len);
    }

    /// <summary>
    /// Converts every line ending (<c>\r\n</c>, <c>\r</c>, <c>\n</c>) to <see cref="Environment.NewLine"/>.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <returns>The string with normalized line endings.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string NormalizeLineEndings(this string str)
    {
        Check.NotNull(str);

        return string.Join(Environment.NewLine, str.Split(LineSeparators, StringSplitOptions.None));
    }

    /// <summary>
    /// Gets the index of the <paramref name="n"/>th occurrence of <paramref name="c"/>.
    /// </summary>
    /// <param name="str">The string to search.</param>
    /// <param name="c">The character to find.</param>
    /// <param name="n">Which occurrence to find, starting at 1.</param>
    /// <returns>The zero-based index, or -1 if there are fewer than <paramref name="n"/> occurrences.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="n"/> is less than 1.</exception>
    public static int NthIndexOf(this string str, char c, int n)
    {
        Check.NotNull(str);
        Check.Positive(n);

        int count = 0;
        for (int i = 0; i < str.Length; i++)
        {
            if (str[i] == c && ++count == n)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Removes the first matching postfix from the end of the string (ordinal).
    /// </summary>
    /// <param name="str">The string. <c>null</c> or empty is returned as is.</param>
    /// <param name="postFixes">The postfixes to try, in order.</param>
    /// <returns>The string without the postfix, or the same string if none matched.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? RemovePostFix(this string? str, params string[] postFixes)
    {
        return str.RemovePostFix(StringComparison.Ordinal, postFixes);
    }

    /// <summary>
    /// Removes the first matching postfix from the end of the string.
    /// </summary>
    /// <param name="str">The string. <c>null</c> or empty is returned as is.</param>
    /// <param name="comparisonType">How to compare.</param>
    /// <param name="postFixes">The postfixes to try, in order.</param>
    /// <returns>The string without the postfix, or the same string if none matched.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? RemovePostFix(this string? str, StringComparison comparisonType, params string[] postFixes)
    {
        if (string.IsNullOrEmpty(str) || postFixes is null)
        {
            return str;
        }

        foreach (string postFix in postFixes)
        {
            if (!string.IsNullOrEmpty(postFix) && str.EndsWith(postFix, comparisonType))
            {
                return str.Left(str.Length - postFix.Length);
            }
        }

        return str;
    }

    /// <summary>
    /// Removes the first matching prefix from the start of the string (ordinal).
    /// </summary>
    /// <param name="str">The string. <c>null</c> or empty is returned as is.</param>
    /// <param name="preFixes">The prefixes to try, in order.</param>
    /// <returns>The string without the prefix, or the same string if none matched.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? RemovePreFix(this string? str, params string[] preFixes)
    {
        return str.RemovePreFix(StringComparison.Ordinal, preFixes);
    }

    /// <summary>
    /// Removes the first matching prefix from the start of the string.
    /// </summary>
    /// <param name="str">The string. <c>null</c> or empty is returned as is.</param>
    /// <param name="comparisonType">How to compare.</param>
    /// <param name="preFixes">The prefixes to try, in order.</param>
    /// <returns>The string without the prefix, or the same string if none matched.</returns>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? RemovePreFix(this string? str, StringComparison comparisonType, params string[] preFixes)
    {
        if (string.IsNullOrEmpty(str) || preFixes is null)
        {
            return str;
        }

        foreach (string preFix in preFixes)
        {
            if (!string.IsNullOrEmpty(preFix) && str.StartsWith(preFix, comparisonType))
            {
                return str.Right(str.Length - preFix.Length);
            }
        }

        return str;
    }

    /// <summary>
    /// Replaces only the first occurrence of <paramref name="search"/>.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="search">The value to find. Cannot be empty.</param>
    /// <param name="replace">The replacement. <c>null</c> removes the match.</param>
    /// <param name="comparisonType">How to compare.</param>
    /// <returns>The string with the first match replaced, or the same string if there is no match.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> or <paramref name="search"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="search"/> is empty.</exception>
    public static string ReplaceFirst(
        this string str,
        string search,
        string? replace,
        StringComparison comparisonType = StringComparison.Ordinal)
    {
        Check.NotNull(str);
        Check.NotNull(search);
        if (search.Length == 0)
        {
            throw new ArgumentException("The value to search for cannot be empty.", nameof(search));
        }

        int position = str.IndexOf(search, comparisonType);
        if (position < 0)
        {
            return str;
        }

        return $"{str.Substring(0, position)}{replace}{str.Substring(position + search.Length)}";
    }

    /// <summary>
    /// Splits the string by a string separator.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="separator">The separator.</param>
    /// <returns>The parts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string[] Split(this string str, string separator)
    {
        // Static call on purpose: 'str.Split(separator, options)' binds to the built-in instance method.
        return Split(str, separator, StringSplitOptions.None);
    }

    /// <summary>
    /// Splits the string by a string separator.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="separator">The separator.</param>
    /// <param name="options">Split options.</param>
    /// <returns>The parts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string[] Split(this string str, string separator, StringSplitOptions options)
    {
        Check.NotNull(str);

        return str.Split(new[] { separator }, options);
    }

    /// <summary>
    /// Splits the string into lines. Recognizes <c>\r\n</c>, <c>\r</c> and <c>\n</c> on every platform.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <returns>The lines.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string[] SplitToLines(this string str)
    {
        return str.SplitToLines(StringSplitOptions.None);
    }

    /// <summary>
    /// Splits the string into lines. Recognizes <c>\r\n</c>, <c>\r</c> and <c>\n</c> on every platform.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <param name="options">Split options.</param>
    /// <returns>The lines.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string[] SplitToLines(this string str, StringSplitOptions options)
    {
        Check.NotNull(str);

        return str.Split(LineSeparators, options);
    }

    /// <summary>
    /// Cuts the string to at most <paramref name="maxLength"/> characters, keeping the start.
    /// </summary>
    /// <param name="str">The string. <c>null</c> returns <c>null</c>.</param>
    /// <param name="maxLength">The maximum length.</param>
    /// <returns>The truncated string.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLength"/> is negative.</exception>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? Truncate(this string? str, int maxLength)
    {
        Check.NotNegative(maxLength);

        if (str is null || str.Length <= maxLength)
        {
            return str;
        }

        return str.Left(maxLength);
    }

    /// <summary>
    /// Cuts the string to at most <paramref name="maxLength"/> characters, keeping the end.
    /// </summary>
    /// <param name="str">The string. <c>null</c> returns <c>null</c>.</param>
    /// <param name="maxLength">The maximum length.</param>
    /// <returns>The truncated string.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLength"/> is negative.</exception>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? TruncateFromBeginning(this string? str, int maxLength)
    {
        Check.NotNegative(maxLength);

        if (str is null || str.Length <= maxLength)
        {
            return str;
        }

        return str.Right(maxLength);
    }

    /// <summary>
    /// Cuts the string to at most <paramref name="maxLength"/> characters and ends it with "..." when cut.
    /// The result is never longer than <paramref name="maxLength"/>.
    /// </summary>
    /// <param name="str">The string. <c>null</c> returns <c>null</c>.</param>
    /// <param name="maxLength">The maximum length, including the postfix.</param>
    /// <returns>The truncated string.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLength"/> is negative.</exception>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? TruncateWithPostfix(this string? str, int maxLength)
    {
        return str.TruncateWithPostfix(maxLength, DefaultTruncationPostfix);
    }

    /// <summary>
    /// Cuts the string to at most <paramref name="maxLength"/> characters and ends it with
    /// <paramref name="postfix"/> when cut. The result is never longer than <paramref name="maxLength"/>.
    /// </summary>
    /// <param name="str">The string. <c>null</c> returns <c>null</c>.</param>
    /// <param name="maxLength">The maximum length, including the postfix.</param>
    /// <param name="postfix">The text that marks a cut, such as "...".</param>
    /// <returns>The truncated string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="postfix"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLength"/> is negative.</exception>
    [return: NotNullIfNotNull(nameof(str))]
    public static string? TruncateWithPostfix(this string? str, int maxLength, string postfix)
    {
        Check.NotNull(postfix);
        Check.NotNegative(maxLength);

        if (str is null || str.Length <= maxLength)
        {
            return str;
        }

        if (maxLength <= postfix.Length)
        {
            return postfix.Left(maxLength);
        }

        return $"{str.Left(maxLength - postfix.Length)}{postfix}";
    }

    /// <summary>
    /// Gets the text between the first <paramref name="start"/> and the next <paramref name="end"/> after it.
    /// </summary>
    /// <example><c>"key=[value]".Between("[", "]")</c> returns <c>"value"</c>.</example>
    /// <param name="str">The string to search.</param>
    /// <param name="start">The opening delimiter.</param>
    /// <param name="end">The closing delimiter.</param>
    /// <param name="comparisonType">How to compare the delimiters.</param>
    /// <returns>The text between the delimiters, or <c>null</c> if either delimiter is missing.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <c>null</c>.</exception>
    public static string? Between(
        this string str,
        string start,
        string end,
        StringComparison comparisonType = StringComparison.Ordinal)
    {
        Check.NotNull(str);
        Check.NotNull(start);
        Check.NotNull(end);

        int startIndex = str.IndexOf(start, comparisonType);
        if (startIndex < 0)
        {
            return null;
        }

        int contentStart = startIndex + start.Length;
        int endIndex = str.IndexOf(end, contentStart, comparisonType);
        if (endIndex < 0)
        {
            return null;
        }

        return str.Substring(contentStart, endIndex - contentStart);
    }

    /// <summary>
    /// Hides the middle of a sensitive value, such as a card number or token.
    /// If nothing would be hidden (the string is too short), every character is masked.
    /// </summary>
    /// <example><c>"4111111111111111".Mask()</c> returns <c>"************1111"</c>.</example>
    /// <param name="str">The value to mask.</param>
    /// <param name="keepStart">How many leading characters stay visible.</param>
    /// <param name="keepEnd">How many trailing characters stay visible.</param>
    /// <param name="maskChar">The character used to hide the rest.</param>
    /// <returns>The masked value, with the same length as the input.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="keepStart"/> or <paramref name="keepEnd"/> is negative.</exception>
    public static string Mask(this string str, int keepStart = 0, int keepEnd = 4, char maskChar = DefaultMaskChar)
    {
        Check.NotNull(str);
        Check.NotNegative(keepStart);
        Check.NotNegative(keepEnd);

        if (keepStart + keepEnd >= str.Length)
        {
            return new string(maskChar, str.Length);
        }

        int maskedLength = str.Length - keepStart - keepEnd;
        return $"{str.Left(keepStart)}{new string(maskChar, maskedLength)}{str.Right(keepEnd)}";
    }

    /// <summary>
    /// Hides the local part of an e-mail address except its first character. The domain stays visible.
    /// A value without '@' is masked completely.
    /// </summary>
    /// <example><c>"ahmad@example.com".MaskEmail()</c> returns <c>"a****@example.com"</c>.</example>
    /// <param name="email">The e-mail address.</param>
    /// <param name="maskChar">The character used to hide the local part.</param>
    /// <returns>The masked address.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="email"/> is <c>null</c>.</exception>
    public static string MaskEmail(this string email, char maskChar = DefaultMaskChar)
    {
        Check.NotNull(email);

        int atIndex = email.LastIndexOf('@');
        if (atIndex < 0)
        {
            return new string(maskChar, email.Length);
        }

        string localPart = email.Substring(0, atIndex);
        string maskedLocalPart = localPart.Length <= 1
            ? new string(maskChar, localPart.Length)
            : localPart.Mask(keepStart: 1, keepEnd: 0, maskChar);

        return $"{maskedLocalPart}{email.Substring(atIndex)}";
    }
}
