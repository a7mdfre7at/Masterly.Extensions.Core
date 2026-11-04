namespace System;

/// <summary>
/// Extension methods for <see cref="Guid"/>.
/// </summary>
public static partial class GuidExtensions
{
    private const int ShortIdLength = 22;

    /// <summary>
    /// Encodes the Guid as a 22-character URL-safe id (Base64url without padding) instead of 36 characters.
    /// Good for URLs, file names and anything a person might copy. Reverse it with <c>FromShortId()</c>.
    /// </summary>
    /// <example><c>Guid.NewGuid().ToShortId()</c> → <c>"fT9xQ2bYkE6pV1n8Lr0aAw"</c></example>
    /// <param name="guid">The Guid.</param>
    /// <returns>The 22-character id, using letters, digits, '-' and '_'.</returns>
    public static string ToShortId(this Guid guid)
    {
        string base64 = Convert.ToBase64String(guid.ToByteArray());

        return base64.Substring(0, ShortIdLength).Replace('+', '-').Replace('/', '_');
    }
}
