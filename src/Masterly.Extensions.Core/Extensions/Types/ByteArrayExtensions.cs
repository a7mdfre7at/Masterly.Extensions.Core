using Masterly.Extensions.Core.Internal;

namespace System;

/// <summary>
/// Extension methods for byte arrays.
/// </summary>
public static class ByteArrayExtensions
{
    /// <summary>
    /// Encodes the bytes as lower-case hex: <c>new byte[] { 255, 0 }</c> → <c>"ff00"</c>. Reverse it with <c>FromHex()</c>.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>Two hex characters per byte.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bytes"/> is <c>null</c>.</exception>
    public static string ToHex(this byte[] bytes)
    {
        Check.NotNull(bytes);

        return HexEncoding.Encode(bytes);
    }

    /// <summary>
    /// Encodes the bytes as Base64url: URL- and file-name-safe Base64 without padding (RFC 4648 §5),
    /// as used in JWTs and tokens in links. Reverse it with <c>FromBase64Url()</c>.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The Base64url text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bytes"/> is <c>null</c>.</exception>
    public static string ToBase64Url(this byte[] bytes)
    {
        Check.NotNull(bytes);

        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
