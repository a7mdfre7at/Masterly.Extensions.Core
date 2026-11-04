namespace System.Collections.Generic;

public static partial class DictionaryExtensions
{
    /// <summary>Operators for dictionaries (C# 14 extension members).</summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    extension<TKey, TValue>(IReadOnlyDictionary<TKey, TValue>)
        where TKey : notnull
    {
        /// <summary>
        /// Combines two dictionaries into a new one; when a key exists in both, the right-hand value wins:
        /// <c>Dictionary&lt;string, string&gt; settings = defaults + overrides;</c>.
        /// The same as <see cref="Merge{TKey, TValue}(IEnumerable{KeyValuePair{TKey, TValue}}, IEnumerable{KeyValuePair{TKey, TValue}})"/>.
        /// </summary>
        /// <param name="first">The base entries.</param>
        /// <param name="second">The overriding entries.</param>
        /// <returns>A new dictionary; neither input is changed.</returns>
        /// <exception cref="ArgumentNullException">Either side is <c>null</c>.</exception>
        public static Dictionary<TKey, TValue> operator +(
            IReadOnlyDictionary<TKey, TValue> first,
            IReadOnlyDictionary<TKey, TValue> second)
        {
            return first.Merge(second);
        }
    }
}
