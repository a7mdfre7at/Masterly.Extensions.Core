using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const int MinCardDigits = 12;
    private const int MaxCardDigits = 19;
    private const int ShortIdLength = 22;

    /// <summary>
    /// Fills named placeholders from an object's properties (or a dictionary's keys), like string interpolation
    /// for templates stored as data — e-mails, notifications, messages from a database.
    /// Supports formats (<c>{Total:C}</c>, <c>{Date:yyyy-MM-dd}</c>), nested paths (<c>{Address.City}</c>)
    /// and <c>{{</c> / <c>}}</c> for literal braces.
    /// </summary>
    /// <example><c>"Hi {Name}, you owe {Balance:C}".FormatWith(user)</c></example>
    /// <param name="template">The template.</param>
    /// <param name="source">The object or dictionary that supplies the values.</param>
    /// <param name="provider">The culture for formatting; the current culture if <c>null</c>.</param>
    /// <returns>The filled-in text. A <c>null</c> value becomes an empty string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="template"/> or <paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">A placeholder names a missing property or key, or a brace is unbalanced.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static string FormatWith(this string template, object source, IFormatProvider? provider = null)
    {
        Check.NotNull(template);
        Check.NotNull(source);

        return TemplateFormatter.Format(template, source, provider ?? TemplateFormatter.DefaultProvider);
    }

    /// <summary>
    /// Returns the English plural of a singular word or phrase: "box" → "boxes", "city" → "cities",
    /// "person" → "people", "credit card" → "credit cards". Keeps the word's capitalization.
    /// </summary>
    /// <param name="word">The singular word or phrase.</param>
    /// <returns>The plural.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="word"/> is <c>null</c>.</exception>
    public static string Pluralize(this string word)
    {
        Check.NotNull(word);

        return EnglishPluralizer.Pluralize(word);
    }

    /// <summary>
    /// Combines a count with the right form of the word: "1 item", "3 items", "0 people".
    /// </summary>
    /// <example><c>"file".ToQuantity(files.Count)</c></example>
    /// <param name="word">The singular word or phrase.</param>
    /// <param name="count">The count.</param>
    /// <returns>The count followed by the singular (for 1 and -1) or the plural.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="word"/> is <c>null</c>.</exception>
    public static string ToQuantity(this string word, int count)
    {
        Check.NotNull(word);

        string form = count is 1 or -1 ? word : EnglishPluralizer.Pluralize(word);
        return $"{count.ToString(CultureInfo.InvariantCulture)} {form}";
    }

    /// <summary>
    /// Checks whether the text is a plausible payment card number: 12 to 19 digits (spaces and dashes allowed)
    /// that pass the Luhn checksum. It catches typos; it does not prove the card exists.
    /// </summary>
    /// <param name="number">The card number. <c>null</c> returns <c>false</c>.</param>
    /// <returns><c>true</c> if the number passes the checks.</returns>
    public static bool IsValidCreditCard(this string? number)
    {
        if (number is null)
        {
            return false;
        }

        string digits = number.Replace(" ", string.Empty).Replace("-", string.Empty);
        if (digits.Length < MinCardDigits || digits.Length > MaxCardDigits)
        {
            return false;
        }

        foreach (char character in digits)
        {
            if (character < '0' || character > '9')
            {
                return false;
            }
        }

        return PassesLuhnCheck(digits);
    }

    /// <summary>
    /// Parses a Roman numeral (case-insensitive) such as "MMXXIV". Only standard forms are accepted.
    /// </summary>
    /// <param name="roman">The Roman numeral.</param>
    /// <returns>The number, from 1 to 3999.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="roman"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a standard Roman numeral ("IIII", "VX", "ABC").</exception>
    public static int FromRoman(this string roman)
    {
        Check.NotNull(roman);

        return RomanNumerals.Parse(roman);
    }

    /// <summary>
    /// Turns a 22-character short id (from <see cref="GuidExtensions.ToShortId"/>) back into the <see cref="Guid"/>.
    /// </summary>
    /// <param name="shortId">The short id.</param>
    /// <returns>The original Guid.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="shortId"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid short id.</exception>
    public static Guid FromShortId(this string shortId)
    {
        Check.NotNull(shortId);

        if (shortId.Length != ShortIdLength || !IsBase64UrlText(shortId))
        {
            throw new FormatException($"'{shortId}' is not a 22-character short id.");
        }

        string base64 = $"{shortId.Replace('-', '+').Replace('_', '/')}==";
        Guid guid = new Guid(Convert.FromBase64String(base64));

        // The last character carries 4 unused bits; only the canonical form is accepted.
        if (guid.ToShortId() != shortId)
        {
            throw new FormatException($"'{shortId}' is not a canonical short id.");
        }

        return guid;
    }

    private static bool PassesLuhnCheck(string digits)
    {
        int sum = 0;
        bool doubleIt = false;

        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int digit = digits[i] - '0';
            if (doubleIt)
            {
                digit *= 2;
                digit = digit > 9 ? digit - 9 : digit;
            }

            sum += digit;
            doubleIt = !doubleIt;
        }

        return sum % 10 == 0;
    }

    private static bool IsBase64UrlText(string text)
    {
        foreach (char character in text)
        {
            bool isAllowed = (character >= 'A' && character <= 'Z')
                || (character >= 'a' && character <= 'z')
                || (character >= '0' && character <= '9')
                || character == '-'
                || character == '_';
            if (!isAllowed)
            {
                return false;
            }
        }

        return true;
    }
}
