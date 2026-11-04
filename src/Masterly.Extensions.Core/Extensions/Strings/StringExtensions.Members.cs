namespace System;

/// <remarks>
/// C# 14 extension members: a property and an operator that read as if <see cref="string"/> declared them.
/// They compile to ordinary static methods, so the library runs anywhere; callers need a C# 14 compiler
/// (the .NET 10 SDK) to use the property and operator syntax.
/// </remarks>
public static partial class StringExtensions
{
    /// <summary>Extension members for <see cref="string"/>.</summary>
    extension(string? text)
    {
        /// <summary>
        /// Indicates whether the text is <c>null</c>, empty or only white space:
        /// <c>if (name.IsBlank) { ... }</c>.
        /// </summary>
        public bool IsBlank => string.IsNullOrWhiteSpace(text);

        /// <summary>
        /// Repeats the text: <c>"ab" * 3</c> is <c>"ababab"</c> and <c>"-" * 40</c> draws a rule.
        /// </summary>
        /// <param name="value">The text to repeat.</param>
        /// <param name="count">How many times. Zero gives an empty string.</param>
        /// <returns>The repeated text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
        public static string operator *(string value, int count)
        {
            return value.Repeat(count);
        }
    }
}
