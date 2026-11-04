namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Lower-case hex encoding and lenient (any case) decoding.
/// </summary>
internal static class HexEncoding
{
    private const string Digits = "0123456789abcdef";

    public static string Encode(byte[] bytes)
    {
        char[] characters = new char[bytes.Length * 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            characters[i * 2] = Digits[bytes[i] >> 4];
            characters[(i * 2) + 1] = Digits[bytes[i] & 0xF];
        }

        return new string(characters);
    }

    /// <summary>Returns <c>null</c> when the text is not hex, so callers can decide how to report it.</summary>
    public static byte[]? Decode(string hex)
    {
        if (hex.Length % 2 != 0)
        {
            return null;
        }

        byte[] bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            int high = DigitValue(hex[i * 2]);
            int low = DigitValue(hex[(i * 2) + 1]);
            if (high < 0 || low < 0)
            {
                return null;
            }

            bytes[i] = (byte)((high << 4) | low);
        }

        return bytes;
    }

    private static int DigitValue(char character)
    {
        return character switch
        {
            >= '0' and <= '9' => character - '0',
            >= 'a' and <= 'f' => character - 'a' + 10,
            >= 'A' and <= 'F' => character - 'A' + 10,
            _ => -1,
        };
    }
}
