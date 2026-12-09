namespace Lydius.Coverage;

/// <summary>What a coverage report says about one line: how often it ran, and its branches if it has any.</summary>
/// <param name="Hits">Times the line ran; 0 means not covered.</param>
/// <param name="Branches">Branches (conditions) on the line; 0 when it has none.</param>
/// <param name="CoveredBranches">Branches that were taken at least once, at most <paramref name="Branches"/>.</param>
public readonly record struct LineCoverage(int Hits, int Branches = 0, int CoveredBranches = 0)
{
    public bool IsCovered => Hits > 0;

    /// <summary>
    /// The same line as two reports (or two classes of one report) saw it: hits add up; branches cannot be told apart
    /// across reports, so the larger counts win.
    /// </summary>
    public LineCoverage Merge(LineCoverage other)
    {
        var branches = Math.Max(Branches, other.Branches);
        return new(
            (int)Math.Min((long)Hits + other.Hits, int.MaxValue),
            branches,
            Math.Min(branches, Math.Max(CoveredBranches, other.CoveredBranches)));
    }

    /// <summary>A line with its counts made sane: no negative hits, covered branches within the branch count.</summary>
    internal static LineCoverage Of(long hits, long branches, long coveredBranches)
    {
        var b = (int)Math.Clamp(branches, 0, int.MaxValue);
        return new((int)Math.Clamp(hits, 0, int.MaxValue), b, (int)Math.Clamp(coveredBranches, 0, b));
    }
}
