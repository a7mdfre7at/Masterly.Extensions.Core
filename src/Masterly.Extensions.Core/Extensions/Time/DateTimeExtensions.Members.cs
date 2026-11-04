namespace System;

/// <summary>
/// Static extension members for <see cref="DateTime"/> (C# 14). They live in their own class because an
/// extension member compiles to a static method, and <c>FromUnixTimeSeconds(long)</c> already exists on
/// <see cref="DateTimeExtensions"/> as the <c>long</c> extension.
/// </summary>
public static class UnixTimeExtensions
{
    /// <summary>Static extension members for <see cref="DateTime"/>.</summary>
    extension(DateTime)
    {
        /// <summary>
        /// Converts Unix time in seconds to a UTC <see cref="DateTime"/>, the way
        /// <see cref="DateTimeOffset.FromUnixTimeSeconds(long)"/> does for <see cref="DateTimeOffset"/>:
        /// <c>DateTime.FromUnixTimeSeconds(1715774400)</c>.
        /// </summary>
        /// <param name="seconds">Seconds since 1970-01-01T00:00:00Z.</param>
        /// <returns>The moment, with <see cref="DateTimeKind.Utc"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside the <see cref="DateTime"/> range.</exception>
        public static DateTime FromUnixTimeSeconds(long seconds)
        {
            return DateTimeExtensions.FromUnixTimeSeconds(seconds);
        }

        /// <summary>
        /// Converts Unix time in milliseconds to a UTC <see cref="DateTime"/>:
        /// <c>DateTime.FromUnixTimeMilliseconds(1715774400000)</c>.
        /// </summary>
        /// <param name="milliseconds">Milliseconds since 1970-01-01T00:00:00Z.</param>
        /// <returns>The moment, with <see cref="DateTimeKind.Utc"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside the <see cref="DateTime"/> range.</exception>
        public static DateTime FromUnixTimeMilliseconds(long milliseconds)
        {
            return DateTimeExtensions.FromUnixTimeMilliseconds(milliseconds);
        }
    }
}
