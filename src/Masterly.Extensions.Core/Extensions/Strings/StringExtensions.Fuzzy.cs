using System.Collections.Generic;
using System.ComponentModel;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class StringExtensions
{
    /// <summary>
    /// Finds the enum member whose name — or <see cref="DescriptionAttribute"/> text — is closest to the text,
    /// ignoring case; a typo-tolerant <see cref="ToEnum{T}(string)"/> for user input, query strings and
    /// configuration files. Uses the same scoring as <see cref="EnumerableExtensions.ClosestMatch(IEnumerable{string}, string)"/>.
    /// </summary>
    /// <example>
    /// <c>"pendng".ToClosestEnum&lt;Status&gt;()</c> returns <c>Status.Pending</c>;
    /// <c>"waiting for payment".ToClosestEnum&lt;Status&gt;()</c> matches a member whose
    /// <c>[Description("Waiting for payment")]</c> says so.
    /// </example>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="text">What the user typed. <c>null</c> or blank returns <c>null</c>.</param>
    /// <returns>The closest member with a similarity of at least 0.5, or <c>null</c> if none is close enough.</returns>
    public static T? ToClosestEnum<T>(this string? text)
        where T : struct, Enum
    {
        return text.ToClosestEnum<T>(FuzzyMatching.DefaultMinSimilarity);
    }

    /// <summary>
    /// Finds the enum member whose name — or <see cref="DescriptionAttribute"/> text — is closest to the text,
    /// ignoring case.
    /// </summary>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="text">What the user typed. <c>null</c> or blank returns <c>null</c>.</param>
    /// <param name="minSimilarity">The lowest acceptable similarity, from 0.0 to 1.0.</param>
    /// <returns>The closest member, or <c>null</c> if none reaches <paramref name="minSimilarity"/>.
    /// Ties go to the member declared first.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minSimilarity"/> is outside 0.0–1.0.</exception>
    public static T? ToClosestEnum<T>(this string? text, double minSimilarity)
        where T : struct, Enum
    {
        if (minSimilarity < 0.0 || minSimilarity > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(minSimilarity), minSimilarity, "Must be between 0.0 and 1.0.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        List<(string Label, T Member)> candidates = GetEnumLabels<T>();
        string? closest = candidates.ConvertAll(candidate => candidate.Label).ClosestMatch(text.Trim(), minSimilarity);
        if (closest is null)
        {
            return null;
        }

        return candidates.Find(candidate => candidate.Label == closest).Member;
    }

    // Every member contributes its name and, when different, its [Description] text, in declaration order,
    // so ties resolve to the member declared first — the same rule ClosestMatch uses.
    private static List<(string Label, T Member)> GetEnumLabels<T>()
        where T : struct, Enum
    {
#if NET5_0_OR_GREATER
        T[] members = Enum.GetValues<T>();
#else
        T[] members = (T[])Enum.GetValues(typeof(T));
#endif
        List<(string Label, T Member)> labels = new List<(string Label, T Member)>(members.Length * 2);
        foreach (T member in members)
        {
            string name = member.ToString();
            labels.Add((name, member));

            string description = member.GetDescription();
            if (description != name)
            {
                labels.Add((description, member));
            }
        }

        return labels;
    }
}
