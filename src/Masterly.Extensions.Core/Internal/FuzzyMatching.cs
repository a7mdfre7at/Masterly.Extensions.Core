namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Shared settings of the "did you mean ...?" helpers (<c>ClosestMatch</c>, <c>ToClosestEnum</c>,
/// <c>GetClosestKey</c>, <c>GetClosest</c>).
/// </summary>
internal static class FuzzyMatching
{
    /// <summary>
    /// The lowest similarity (see <c>StringExtensions.Similarity</c>) that still counts as a match.
    /// </summary>
    public const double DefaultMinSimilarity = 0.5;
}
