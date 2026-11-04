using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    private const string Sha256SignaturePrefix = "sha256=";
    private const int Sha256Length = 32;
    private const int MaxEmailLength = 254;
    private const int MinIbanLength = 15;
    private const int MaxIbanLength = 34;
    private const int IbanModulus = 97;
    private const int MaxBase64Padding = 2;
    private const int Base64BlockLength = 4;
    private const char Base64Padding = '=';
    private const char ZeroWidthNonJoiner = '‌';
    private const char ZeroWidthJoiner = '‍';
    private const char MaxAsciiCharacter = '\u007F';
    private const int FirstTagCharacter = 0xE0000;
    private const int CancelTag = 0xE007F;
    private const int TagDigitZero = 0xE0030;
    private const int TagDigitNine = 0xE0039;
    private const int TagSmallLetterA = 0xE0061;
    private const int TagSmallLetterZ = 0xE007A;
    private const int WavingBlackFlag = 0x1F3F4;
    private const int MaxFlagTagLength = 7;

    // Characters that end the authority of a URL ('\' counts as '/' in http and https URLs).
    private static readonly char[] AuthorityTerminators = { '/', '\\', '?', '#' };

    // Code points whose canonical combining class is Virama (9), sorted for binary search: the IDNA2008 CONTEXTJ
    // rules (RFC 5892 appendix A.1 and A.2) allow a joiner after one of them.
    private static readonly int[] ViramaCodePoints =
    {
        0x094D, 0x09CD, 0x0A4D, 0x0ACD, 0x0B4D, 0x0BCD, 0x0C4D, 0x0CCD, 0x0D3B, 0x0D3C, 0x0D4D, 0x0DCA, 0x0E3A,
        0x0EBA, 0x0F84, 0x1039, 0x103A, 0x1714, 0x1715, 0x1734, 0x17D2, 0x1A60, 0x1B44, 0x1BAA, 0x1BAB, 0x1BF2,
        0x1BF3, 0x2D7F, 0xA806, 0xA82C, 0xA8C4, 0xA953, 0xA9C0, 0xAAF6, 0xABED, 0x10A3F, 0x11046, 0x11070,
        0x1107F, 0x110B9, 0x11133, 0x11134, 0x111C0, 0x11235, 0x112EA, 0x1134D, 0x11442, 0x114C2, 0x115BF,
        0x1163F, 0x116B6, 0x1172B, 0x11839, 0x1193D, 0x1193E, 0x119E0, 0x11A34, 0x11A47, 0x11A99, 0x11C3F,
        0x11D44, 0x11D45, 0x11D97, 0x11F41, 0x11F42,
    };

    // Blocks of the scripts whose letters join (Arabic, Syriac, N'Ko, Mandaic, Mongolian, Phags-pa, Manichaean,
    // Psalter Pahlavi, Hanifi Rohingya, Sogdian, Old Uyghur, Chorasmian, Adlam): pairs of first and last code point.
    private static readonly int[] JoiningScriptRanges =
    {
        0x0600, 0x08FF, 0x1800, 0x18AF, 0xA840, 0xA87F, 0x10AC0, 0x10AFF, 0x10B80, 0x10BAF,
        0x10D00, 0x10D3F, 0x10F30, 0x10FDF, 0x1E900, 0x1E95F,
    };

    /// <summary>
    /// Computes the HMAC-SHA256 of the text (UTF-8) with <paramref name="secret"/>, as lower-case hex —
    /// the format most webhook providers send.
    /// </summary>
    /// <param name="payload">The message, usually the raw request body.</param>
    /// <param name="secret">The shared secret.</param>
    /// <returns>64 lower-case hex characters.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="payload"/> or <paramref name="secret"/> is <c>null</c>.</exception>
    public static string ToHmacSha256(this string payload, string secret)
    {
        return ComputeHmacSha256(payload, secret).ToHex();
    }

    /// <summary>
    /// Checks a webhook signature: computes the HMAC-SHA256 of the payload and compares it with
    /// <paramref name="signature"/> in constant time (so attackers cannot guess it byte by byte from response times).
    /// Accepts hex in any case, Base64, and an optional <c>sha256=</c> prefix (GitHub style).
    /// </summary>
    /// <example><c>if (!body.VerifyHmacSha256(secret, Request.Headers["X-Hub-Signature-256"])) return Unauthorized();</c></example>
    /// <param name="payload">The raw request body, exactly as received.</param>
    /// <param name="secret">The shared secret.</param>
    /// <param name="signature">The signature from the request. <c>null</c> or malformed returns <c>false</c>.</param>
    /// <returns><c>true</c> only if the signature matches.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="payload"/> or <paramref name="secret"/> is <c>null</c>.</exception>
    public static bool VerifyHmacSha256(this string payload, string secret, string? signature)
    {
        byte[] expected = ComputeHmacSha256(payload, secret);
        byte[]? actual = DecodeSignature(signature);

        return actual is not null && CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    /// <summary>
    /// Decodes hex text (any case, no separators) into bytes. The reverse of <c>ToHex()</c>.
    /// </summary>
    /// <param name="hex">The hex text, two characters per byte.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="hex"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">The length is odd or a character is not a hex digit.</exception>
    public static byte[] FromHex(this string hex)
    {
        Check.NotNull(hex);

        return HexEncoding.Decode(hex) ?? throw new FormatException($"'{hex}' is not valid hex text.");
    }

    /// <summary>
    /// Encodes the text (UTF-8) as Base64url: URL- and file-name-safe Base64 without padding (RFC 4648 §5).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The Base64url text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <c>null</c>.</exception>
    public static string ToBase64Url(this string text)
    {
        Check.NotNull(text);

        return Encoding.UTF8.GetBytes(text).ToBase64Url();
    }

    /// <summary>
    /// Decodes Base64url text (with or without padding) into bytes. The reverse of <c>ToBase64Url()</c>.
    /// Only the Base64url alphabet is accepted (<c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, '-', '_'), optionally followed
    /// by up to two '=' padding characters; standard Base64 ('+', '/') and white space are rejected.
    /// </summary>
    /// <param name="base64Url">The Base64url text.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="base64Url"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">
    /// The text contains a character outside the Base64url alphabet, has more than two padding characters or padding
    /// where no block is incomplete (such as <c>"=="</c>), or has a length that is not valid Base64url.
    /// </exception>
    public static byte[] FromBase64Url(this string base64Url)
    {
        Check.NotNull(base64Url);

        string unpadded = base64Url.TrimEnd(Base64Padding);
        int padding = base64Url.Length - unpadded.Length;
        bool hasValidPadding = padding == 0
            || (padding <= MaxBase64Padding && unpadded.Length % Base64BlockLength != 0);
        if (!hasValidPadding || !IsBase64UrlText(unpadded))
        {
            throw new FormatException(
                "The text is not Base64url: use only A-Z, a-z, 0-9, '-' and '_', optionally followed by '=' padding.");
        }

        string base64 = unpadded.Replace('-', '+').Replace('_', '/');
        int missing = (Base64BlockLength - (base64.Length % Base64BlockLength)) % Base64BlockLength;
        return Convert.FromBase64String(base64.PadRight(base64.Length + missing, Base64Padding));
    }

    /// <summary>
    /// Checks whether the text looks like a deliverable e-mail address (a practical subset of RFC 5322:
    /// <c>name@domain.tld</c>, ASCII only, no spaces, no display names, at most 64 characters before the '@' and
    /// 254 in all). Leading or trailing white space, including a final line break, makes it invalid.
    /// </summary>
    /// <param name="email">The text. <c>null</c> returns <c>false</c>.</param>
    /// <returns><c>true</c> if the address is well formed. It does not check that the mailbox exists.</returns>
    public static bool IsValidEmail(this string? email)
    {
        return email is not null && email.Length <= MaxEmailLength && TextPatterns.IsEmail(email);
    }

    /// <summary>
    /// Checks whether the text is an absolute http or https URL. The text is not trimmed: any white space, control
    /// character (such as a line break) or invisible format character (such as U+200B zero-width space, U+2060
    /// word joiner, U+FEFF, a bidirectional control such as U+202E, or a character outside the BMP such as the
    /// language tag U+E0001 or a stray tag character U+E0041) anywhere in the text returns <c>false</c>, and so
    /// does an unpaired surrogate, even where <c>Uri</c> would percent-encode it, so the raw text is safe to reuse
    /// as validated.
    /// <para>
    /// Some format characters that legitimate text needs are allowed in context. U+200C zero-width non-joiner and
    /// U+200D zero-width joiner are allowed only between two non-ASCII characters that are not joiners (emoji ZWJ
    /// sequences such as a family emoji, Persian and Indic words), and never in the user information before the
    /// '@'. Tag characters are allowed only in an emoji subdivision flag (such as the England, Scotland and Wales
    /// flags): U+1F3F4 waving black flag, then one to seven tag digits U+E0030–U+E0039 or lower-case tag letters
    /// U+E0061–U+E007A, then the cancel tag U+E007F; any other tag character (such as hidden ASCII text after a
    /// symbol) returns <c>false</c>. In the host, tag characters are never allowed, and a joiner must also meet the
    /// IDNA2008 context rules: it follows a virama (such as U+094D in Devanagari), or it is a U+200C between two
    /// joining letters (Arabic, Persian, Syriac, ...); where the platform's IDN support is available (not in
    /// globalization-invariant mode), the host must also convert to its ASCII (punycode) form.
    /// </para>
    /// </summary>
    /// <example><c>"http://می‌خواهم.ir/".IsValidUrl()</c> → <c>true</c></example>
    /// <param name="url">The text. <c>null</c> returns <c>false</c>.</param>
    /// <returns><c>true</c> for absolute http/https URLs with a host.</returns>
    public static bool IsValidUrl(this string? url)
    {
        return !string.IsNullOrEmpty(url)
            && !ContainsHiddenCharacter(url)
            && Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && uri.Host.Length > 0
            && !HasJoinerInUserInfo(url)
            && HasValidHostJoiners(uri);
    }

    /// <summary>
    /// Checks an IBAN (international bank account number) with the ISO 13616 mod-97 checksum.
    /// Spaces are allowed and case is ignored. Every other character must be an ASCII letter (<c>A-Z</c>,
    /// <c>a-z</c>) or an ASCII digit (<c>0-9</c>); other Unicode letters and digits (Arabic-Indic, full-width, ...)
    /// make it invalid. Country-specific lengths are not checked.
    /// </summary>
    /// <example><c>"JO94 CBJO 0010 0000 0000 0131 0003 02".IsValidIban()</c> → <c>true</c></example>
    /// <param name="iban">The IBAN. <c>null</c> returns <c>false</c>.</param>
    /// <returns><c>true</c> if the format and checksum are valid.</returns>
    public static bool IsValidIban(this string? iban)
    {
        if (iban is null)
        {
            return false;
        }

        // Checked before upper-casing, so a non-ASCII letter (such as the dotless i) cannot become an ASCII one.
        string compact = iban.Replace(" ", string.Empty);
        if (compact.Length < MinIbanLength || compact.Length > MaxIbanLength || !IsAsciiLettersAndDigits(compact))
        {
            return false;
        }

        compact = compact.ToUpperInvariant();
        bool hasValidShape = IsAsciiUpperLetter(compact[0]) && IsAsciiUpperLetter(compact[1])
            && IsAsciiDigit(compact[2]) && IsAsciiDigit(compact[3]);

        return hasValidShape && IbanRemainder($"{compact.Substring(4)}{compact.Substring(0, 4)}") == 1;
    }

    /// <summary>
    /// Checks whether the text is valid JSON (any value: object, array, string, number, true, false, null).
    /// </summary>
    /// <param name="json">The text. <c>null</c> or empty returns <c>false</c>.</param>
    /// <returns><c>true</c> if System.Text.Json can parse it.</returns>
    public static bool IsValidJson(this string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return true;
        }
        catch (JsonException)
        {
            // Expected for invalid input: a validation method reports failure as false.
            return false;
        }
        catch (ArgumentException)
        {
            // Text with an unpaired surrogate (such as a string cut in the middle of an emoji) cannot be transcoded
            // to UTF-8 for parsing, so it is not valid JSON either.
            return false;
        }
    }

    private static byte[] ComputeHmacSha256(string payload, string secret)
    {
        Check.NotNull(payload);
        Check.NotNull(secret);

        using HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
    }

    private static byte[]? DecodeSignature(string? signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return null;
        }

        string value = signature.Trim();
        if (value.StartsWith(Sha256SignaturePrefix, StringComparison.OrdinalIgnoreCase))
        {
            value = value.Substring(Sha256SignaturePrefix.Length);
        }

        byte[]? decoded = HexEncoding.Decode(value);
        if (decoded is null && value.IsBase64())
        {
            decoded = Convert.FromBase64String(value);
        }

        return decoded is { Length: Sha256Length } ? decoded : null;
    }

    // Letters count as two digits (A = 10 ... Z = 35); the remainder is computed digit by digit to avoid big numbers.
    private static int IbanRemainder(string rearranged)
    {
        int remainder = 0;
        foreach (char character in rearranged)
        {
            if (IsAsciiDigit(character))
            {
                remainder = ((remainder * 10) + (character - '0')) % IbanModulus;
            }
            else if (character >= 'A' && character <= 'Z')
            {
                remainder = ((remainder * 100) + (character - 'A' + 10)) % IbanModulus;
            }
            else
            {
                return -1;
            }
        }

        return remainder;
    }

    private static bool IsAsciiLettersAndDigits(string text)
    {
        foreach (char character in text)
        {
            bool isLetter = IsAsciiUpperLetter(character) || (character >= 'a' && character <= 'z');
            if (!isLetter && !IsAsciiDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// <c>true</c> when the text has a white-space, control or invisible format (Unicode category Cf) code point,
    /// or an unpaired surrogate. Works per code point, so format characters outside the BMP (such as the tag
    /// characters U+E0001 and U+E0041) are found too. A joiner U+200C or U+200D is allowed between two non-ASCII
    /// code points that are not joiners, and tag characters are allowed only in an emoji subdivision flag (U+1F3F4,
    /// one to seven tag digits or lower-case tag letters, then U+E007F).
    /// </summary>
    private static bool ContainsHiddenCharacter(string text)
    {
        int index = 0;
        while (index < text.Length)
        {
            if (IsHiddenCodePoint(text, index))
            {
                return true;
            }

            int next = index + CodePointLength(text, index);
            index = CodePointAt(text, index) == WavingBlackFlag ? SkipFlagTagSpec(text, next) : next;
        }

        return false;
    }

    /// <summary>
    /// Checks the code point at <paramref name="index"/>; for a valid surrogate pair the category is that of the
    /// whole code point, and for an unpaired surrogate it is <see cref="UnicodeCategory.Surrogate"/>.
    /// </summary>
    private static bool IsHiddenCodePoint(string text, int index)
    {
        if (IsJoiner(text[index]))
        {
            return !IsJoinerBetweenNonAscii(text, index);
        }

        UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(text, index);
        return char.IsWhiteSpace(text, index)
            || category is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate;
    }

    /// <summary>
    /// A joiner only has a visible effect between two non-ASCII characters (an emoji ZWJ sequence, Persian or Indic
    /// text); at either end, next to ASCII or next to another joiner it would only hide data in the text.
    /// </summary>
    private static bool IsJoinerBetweenNonAscii(string text, int index)
    {
        int previous = PreviousCodePointIndex(text, index);
        int next = index + 1;
        return previous >= 0
            && next < text.Length
            && CanSurroundJoiner(text[previous])
            && CanSurroundJoiner(text[next]);
    }

    private static bool CanSurroundJoiner(char character)
    {
        return character > MaxAsciiCharacter && !IsJoiner(character);
    }

    /// <summary>
    /// Returns the index after a complete subdivision-flag tag specification that starts at
    /// <paramref name="start"/> (one to seven tag digits or lower-case tag letters, then the cancel tag U+E007F);
    /// returns <paramref name="start"/> when there is none, so any other tag characters are still checked as hidden
    /// characters.
    /// </summary>
    private static int SkipFlagTagSpec(string text, int start)
    {
        int index = start;
        int length = 0;
        while (index < text.Length && IsFlagTag(CodePointAt(text, index)))
        {
            index += CodePointLength(text, index);
            length++;
        }

        bool isComplete = length is > 0 and <= MaxFlagTagLength
            && index < text.Length
            && CodePointAt(text, index) == CancelTag;
        return isComplete ? index + CodePointLength(text, index) : start;
    }

    private static bool IsFlagTag(int codePoint)
    {
        return codePoint is (>= TagDigitZero and <= TagDigitNine) or (>= TagSmallLetterA and <= TagSmallLetterZ);
    }

    /// <summary>
    /// <c>true</c> when the raw user information (the text before the '@' in the authority) has a joiner: two user
    /// names that look the same would then be different.
    /// </summary>
    private static bool HasJoinerInUserInfo(string url)
    {
        int start = url.IndexOf(':') + 1;
        while (start < url.Length && url[start] is '/' or '\\')
        {
            start++;
        }

        int end = url.IndexOfAny(AuthorityTerminators, start);
        int authorityEnd = end < 0 ? url.Length : end;
        int at = authorityEnd > start ? url.LastIndexOf('@', authorityEnd - 1, authorityEnd - start) : -1;
        if (at <= start)
        {
            return false;
        }

        return url.IndexOf(ZeroWidthNonJoiner, start, at - start) >= 0
            || url.IndexOf(ZeroWidthJoiner, start, at - start) >= 0;
    }

    /// <summary>
    /// <c>true</c> when the host has no tag character and each joiner in it meets the IDNA2008 context rules
    /// (approximated here so that they also hold where the platform does not check them, as in
    /// globalization-invariant mode) and the platform can convert the host to its ASCII form.
    /// </summary>
    private static bool HasValidHostJoiners(Uri uri)
    {
        string host = uri.Host;
        if (ContainsTagCharacter(host))
        {
            return false;
        }

        if (host.IndexOf(ZeroWidthNonJoiner) < 0 && host.IndexOf(ZeroWidthJoiner) < 0)
        {
            return true;
        }

        return HasJoinerContext(host) && HasIdnHost(uri);
    }

    private static bool ContainsTagCharacter(string text)
    {
        for (int index = 0; index < text.Length; index += CodePointLength(text, index))
        {
            if (CodePointAt(text, index) is >= FirstTagCharacter and <= CancelTag)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// IDNA2008 CONTEXTJ (RFC 5892 appendix A.1 and A.2): a joiner follows a virama (a code point whose canonical
    /// combining class is Virama, not just any combining mark), or a U+200C sits between joining letters, skipping
    /// transparent combining marks on either side.
    /// </summary>
    private static bool HasJoinerContext(string host)
    {
        for (int index = 0; index < host.Length; index++)
        {
            if (!IsJoiner(host[index]))
            {
                continue;
            }

            int previous = PreviousCodePointIndex(host, index);
            bool followsVirama = previous >= 0 && IsVirama(CodePointAt(host, previous));
            bool joinsLetters = host[index] == ZeroWidthNonJoiner
                && IsJoiningLetter(host, SkipMarksBackward(host, previous))
                && IsJoiningLetter(host, SkipMarksForward(host, index + 1));
            if (!followsVirama && !joinsLetters)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The platform's IDN conversion (where available) checks the full IDNA rules for the host.</summary>
    private static bool HasIdnHost(Uri uri)
    {
        try
        {
            return uri.IdnHost.Length > 0;
        }
        catch (UriFormatException)
        {
            // Expected when the IDNA rules reject a joiner here: a validation method reports failure as false.
            return false;
        }
    }

    private static bool IsVirama(int codePoint)
    {
        return Array.BinarySearch(ViramaCodePoints, codePoint) >= 0;
    }

    private static int SkipMarksBackward(string text, int index)
    {
        while (index >= 0 && IsCombiningMark(text, index))
        {
            index = PreviousCodePointIndex(text, index);
        }

        return index;
    }

    private static int SkipMarksForward(string text, int index)
    {
        while (index < text.Length && IsCombiningMark(text, index))
        {
            index += CodePointLength(text, index);
        }

        return index;
    }

    private static bool IsJoiningLetter(string text, int index)
    {
        if (index < 0 || index >= text.Length || !char.IsLetter(text, index))
        {
            return false;
        }

        int codePoint = CodePointAt(text, index);
        for (int range = 0; range < JoiningScriptRanges.Length; range += 2)
        {
            if (codePoint >= JoiningScriptRanges[range] && codePoint <= JoiningScriptRanges[range + 1])
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsCombiningMark(string text, int index)
    {
        UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(text, index);
        return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    }

    private static bool IsJoiner(char character)
    {
        return character is ZeroWidthNonJoiner or ZeroWidthJoiner;
    }

    private static int CodePointAt(string text, int index)
    {
        return char.IsSurrogatePair(text, index) ? char.ConvertToUtf32(text, index) : text[index];
    }

    private static int CodePointLength(string text, int index)
    {
        return char.IsSurrogatePair(text, index) ? 2 : 1;
    }

    /// <summary>The index of the code point before <paramref name="index"/>, or -1 at the start.</summary>
    private static int PreviousCodePointIndex(string text, int index)
    {
        if (index <= 0)
        {
            return -1;
        }

        return index >= 2 && char.IsSurrogatePair(text, index - 2) ? index - 2 : index - 1;
    }

    private static bool IsAsciiUpperLetter(char character)
    {
        return character >= 'A' && character <= 'Z';
    }

    private static bool IsAsciiDigit(char character)
    {
        return character >= '0' && character <= '9';
    }
}
