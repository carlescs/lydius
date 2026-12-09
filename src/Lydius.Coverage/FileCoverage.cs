namespace Lydius.Coverage;

/// <summary>The coverable lines of one file, by line number (1-based).</summary>
/// <param name="Path">
/// As the report names it while parsing; relative to the repository root, with forward slashes, once
/// <see cref="CoverageReader"/> has resolved it.
/// </param>
public sealed class FileCoverage(string path)
{
    /// <summary>Lines past this are left out: no source file is that long.</summary>
    public const int MaxLine = 10_000_000;

    public string Path { get; } = path;

    public SortedDictionary<int, LineCoverage> Lines { get; } = [];

    public int CoverableLines => Lines.Count;

    public int CoveredLines => Lines.Values.Count(l => l.IsCovered);

    public int Branches => Lines.Values.Sum(l => l.Branches);

    public int CoveredBranches => Lines.Values.Sum(l => l.CoveredBranches);

    /// <summary>Adds a line, merging it with what the file already says about that line.</summary>
    public void Add(int line, LineCoverage coverage)
    {
        if (line is < 1 or > MaxLine)
        {
            return;
        }

        Lines[line] = Lines.TryGetValue(line, out var existing) ? existing.Merge(coverage) : coverage;
    }

    /// <summary>Adds every line of <paramref name="other"/>.</summary>
    public void Add(FileCoverage other)
    {
        ArgumentNullException.ThrowIfNull(other);
        foreach (var (line, coverage) in other.Lines)
        {
            Add(line, coverage);
        }
    }
}
