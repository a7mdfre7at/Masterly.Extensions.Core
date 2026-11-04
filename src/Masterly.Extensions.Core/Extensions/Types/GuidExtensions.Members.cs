namespace System;

public static partial class GuidExtensions
{
    /// <summary>Extension members for <see cref="Guid"/> values.</summary>
    extension(Guid guid)
    {
        /// <summary>
        /// Indicates whether the value is <see cref="Guid.Empty"/>: <c>if (order.Id.IsEmpty) { ... }</c>.
        /// </summary>
        public bool IsEmpty => guid == Guid.Empty;
    }

    /// <summary>Static extension members for <see cref="Guid"/>.</summary>
    extension(Guid)
    {
        /// <summary>
        /// Creates a new random id in the 22-character URL-safe form of <see cref="ToShortId(Guid)"/>:
        /// <c>string id = Guid.NewShortId();</c>.
        /// </summary>
        /// <returns>The short id of a new <see cref="Guid"/>.</returns>
        public static string NewShortId()
        {
            return Guid.NewGuid().ToShortId();
        }
    }
}
