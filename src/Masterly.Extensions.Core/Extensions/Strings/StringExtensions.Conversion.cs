using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const char SlugSeparator = '-';

    /// <summary>
    /// Parses the string as an enum value (by name or number, case-sensitive).
    /// </summary>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="value">The text to parse.</param>
    /// <returns>The enum value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="value"/> is not a member of <typeparamref name="T"/>.</exception>
    public static T ToEnum<T>(this string value)
        where T : struct, Enum
    {
        return value.ToEnum<T>(ignoreCase: false);
    }

    /// <summary>
    /// Parses the string as an enum value (by name or number).
    /// </summary>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="value">The text to parse.</param>
    /// <param name="ignoreCase"><c>true</c> to ignore case.</param>
    /// <returns>The enum value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="value"/> is not a member of <typeparamref name="T"/>.</exception>
    public static T ToEnum<T>(this string value, bool ignoreCase)
        where T : struct, Enum
    {
        Check.NotNull(value);

        return (T)Enum.Parse(typeof(T), value, ignoreCase);
    }

    /// <summary>
    /// Computes the MD5 hash of the UTF-8 bytes, as upper-case hex.
    /// Use only for checksums and cache keys — MD5 is not safe for passwords or signatures.
    /// </summary>
    /// <param name="str">The text to hash.</param>
    /// <returns>32 upper-case hex characters.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string ToMd5(this string str)
    {
        Check.NotNull(str);

#if NET5_0_OR_GREATER
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(str)));
#else
        using MD5 md5 = MD5.Create();
        return ToHex(md5.ComputeHash(Encoding.UTF8.GetBytes(str)));
#endif
    }

    /// <summary>
    /// Computes the SHA-256 hash of the UTF-8 bytes, as upper-case hex.
    /// </summary>
    /// <param name="str">The text to hash.</param>
    /// <returns>64 upper-case hex characters.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string ToSha256(this string str)
    {
        Check.NotNull(str);

#if NET5_0_OR_GREATER
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(str)));
#else
        using SHA256 sha256 = SHA256.Create();
        return ToHex(sha256.ComputeHash(Encoding.UTF8.GetBytes(str)));
#endif
    }

    /// <summary>
    /// Converts the string to bytes using UTF-8.
    /// </summary>
    /// <param name="str">The text.</param>
    /// <returns>The UTF-8 bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static byte[] GetBytes(this string str)
    {
        return str.GetBytes(Encoding.UTF8);
    }

    /// <summary>
    /// Converts the string to bytes using the given encoding.
    /// </summary>
    /// <param name="str">The text.</param>
    /// <param name="encoding">The encoding.</param>
    /// <returns>The encoded bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> or <paramref name="encoding"/> is <c>null</c>.</exception>
    public static byte[] GetBytes(this string str, Encoding encoding)
    {
        Check.NotNull(str);
        Check.NotNull(encoding);

        return encoding.GetBytes(str);
    }

    /// <summary>
    /// Encodes the UTF-8 bytes of the text as Base64. Reverse it with <see cref="FromBase64(string)"/>.
    /// </summary>
    /// <example><c>"Hello".ToBase64()</c> returns <c>"SGVsbG8="</c>.</example>
    /// <param name="text">The text.</param>
    /// <returns>The Base64 text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string ToBase64(this string text)
    {
        return text.ToBase64(Encoding.UTF8);
    }

    /// <summary>
    /// Encodes the text as Base64 using the given encoding.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="encoding">The encoding that turns the text into bytes.</param>
    /// <returns>The Base64 text.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> or <paramref name="encoding"/> is <c>null</c>.
    /// </exception>
    public static string ToBase64(this string text, Encoding encoding)
    {
        Check.NotNull(text);
        Check.NotNull(encoding);

        return Convert.ToBase64String(encoding.GetBytes(text));
    }

    /// <summary>
    /// Decodes Base64 text produced by <see cref="ToBase64(string)"/> back to a UTF-8 string.
    /// </summary>
    /// <example><c>"SGVsbG8=".FromBase64()</c> returns <c>"Hello"</c>.</example>
    /// <param name="base64">The Base64 text.</param>
    /// <returns>The decoded text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="base64"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException"><paramref name="base64"/> is not valid Base64.</exception>
    public static string FromBase64(this string base64)
    {
        return base64.FromBase64(Encoding.UTF8);
    }

    /// <summary>
    /// Decodes Base64 text back to a string using the given encoding.
    /// </summary>
    /// <param name="base64">The Base64 text.</param>
    /// <param name="encoding">The encoding that turns the bytes into text.</param>
    /// <returns>The decoded text.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="base64"/> or <paramref name="encoding"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="FormatException"><paramref name="base64"/> is not valid Base64.</exception>
    public static string FromBase64(this string base64, Encoding encoding)
    {
        Check.NotNull(base64);
        Check.NotNull(encoding);

        return encoding.GetString(Convert.FromBase64String(base64));
    }

    /// <summary>
    /// Puts the UTF-8 bytes of the text in a readable <see cref="MemoryStream"/> positioned at the start.
    /// The caller owns the stream and should dispose it.
    /// </summary>
    /// <example><c>using Stream body = json.ToStream();</c></example>
    /// <param name="text">The text.</param>
    /// <returns>A stream over the UTF-8 bytes, positioned at 0.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static Stream ToStream(this string text)
    {
        return text.ToStream(Encoding.UTF8);
    }

    /// <summary>
    /// Puts the encoded bytes of the text in a readable <see cref="MemoryStream"/> positioned at the start.
    /// The caller owns the stream and should dispose it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="encoding">The encoding that turns the text into bytes.</param>
    /// <returns>A stream over the encoded bytes, positioned at 0.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> or <paramref name="encoding"/> is <c>null</c>.
    /// </exception>
    public static Stream ToStream(this string text, Encoding encoding)
    {
        Check.NotNull(text);
        Check.NotNull(encoding);

        return new MemoryStream(encoding.GetBytes(text), writable: false);
    }

    /// <summary>
    /// Deserializes a JSON string with System.Text.Json. The counterpart of <c>ToJsonString</c>.
    /// </summary>
    /// <typeparam name="T">The type to create.</typeparam>
    /// <param name="json">The JSON text.</param>
    /// <param name="options">Serializer options, or <c>null</c> for the defaults.</param>
    /// <returns>The deserialized value (<c>null</c> for the JSON literal <c>null</c>).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <c>null</c>.</exception>
    /// <exception cref="JsonException">The text is not valid JSON for <typeparamref name="T"/>.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    public static T? FromJson<T>(this string json, JsonSerializerOptions? options = null)
    {
        Check.NotNull(json);

        return JsonSerializer.Deserialize<T>(json, options);
    }

    /// <summary>
    /// Removes accents and other combining marks: "Crème brûlée" → "Creme brulee".
    /// Also removes Arabic diacritics (harakat).
    /// </summary>
    /// <param name="str">The text.</param>
    /// <returns>The text without combining marks.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    public static string RemoveDiacritics(this string str)
    {
        Check.NotNull(str);

        string decomposed = str.Normalize(NormalizationForm.FormD);
        StringBuilder builder = new StringBuilder(decomposed.Length);

        foreach (char character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Builds a URL-friendly slug: lower-case, accents removed, words joined by '-'.
    /// Letters from any script are kept, so non-Latin titles still produce readable slugs.
    /// </summary>
    /// <example><c>"Héllo, Wörld! 2024".ToSlug()</c> returns <c>"hello-world-2024"</c>.</example>
    /// <param name="str">The text.</param>
    /// <param name="maxLength">The maximum length, or <c>null</c> for no limit. A cut never leaves a trailing '-'.</param>
    /// <returns>The slug. May be empty if the text has no letters or digits.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLength"/> is not positive.</exception>
    public static string ToSlug(this string str, int? maxLength = null)
    {
        Check.NotNull(str);
        if (maxLength.HasValue)
        {
            Check.Positive(maxLength.Value, nameof(maxLength));
        }

        string slug = BuildSlug(str.RemoveDiacritics().ToLowerInvariant());

        if (maxLength.HasValue && slug.Length > maxLength.Value)
        {
            slug = slug.Substring(0, maxLength.Value).TrimEnd(SlugSeparator);
        }

        return slug;
    }

    private static string BuildSlug(string text)
    {
        StringBuilder builder = new StringBuilder(text.Length);
        bool pendingSeparator = false;

        foreach (char character in text)
        {
            if (!char.IsLetterOrDigit(character))
            {
                pendingSeparator = builder.Length > 0;
                continue;
            }

            if (pendingSeparator)
            {
                builder.Append(SlugSeparator);
                pendingSeparator = false;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

#if !NET5_0_OR_GREATER
    private static string ToHex(byte[] bytes)
    {
        StringBuilder builder = new StringBuilder(bytes.Length * 2);
        foreach (byte value in bytes)
        {
            builder.Append(value.ToString("X2", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }
#endif
}
