using System.Text.Json;
using Lydius.Core.Contracts;

namespace Lydius.Api.Analyses;

/// <summary>One file of an analysis's stored coverage.</summary>
/// <param name="Lines">As uploaded: <c>[line, hits]</c> or <c>[line, hits, branches, coveredBranches]</c>, sorted.</param>
/// <param name="Changed">The coverable lines that changed since the baseline; null for none.</param>
internal sealed record StoredFileCoverage(string Path, int[][] Lines, int[]? Changed)
{
    public int CoverableLines => Lines.Length;

    public int CoveredLines => Lines.Count(l => l[1] > 0);

    public int Branches => Lines.Sum(BranchesOf);

    public int CoveredBranches => Lines.Sum(CoveredBranchesOf);

    public int NewCoverableLines => Changed?.Length ?? 0;

    public int NewCoveredLines => Changed is null ? 0 : NewLines().Count(l => l[1] > 0);

    public IEnumerable<int[]> NewLines()
    {
        var changed = Changed?.ToHashSet() ?? [];
        return Lines.Where(l => changed.Contains(l[0]));
    }

    public static int BranchesOf(int[] line) => line.Length >= 4 ? line[2] : 0;

    public static int CoveredBranchesOf(int[] line) => line.Length >= 4 ? line[3] : 0;
}

/// <summary>
/// How an analysis's per-line coverage is stored: one <c>ContentBlob</c> of JSON, files sorted by path, changed lines
/// kept only where they are coverable, so identical coverage is stored once (ADR 0037, 0048).
/// </summary>
internal static class CoverageJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(UploadedCoverage coverage)
    {
        var files = coverage.Files
            .Where(f => f.Lines.Count > 0)
            .OrderBy(f => f.Path, StringComparer.Ordinal)
            .Select(f =>
            {
                var coverable = f.Lines.Select(l => l[0]).ToHashSet();
                var changed = coverage.ChangesSince is null
                    ? null
                    : f.ChangedLines?.Where(coverable.Contains).Distinct().Order().ToArray();
                return new StoredFileCoverage(f.Path, [.. f.Lines], changed is { Length: > 0 } ? changed : null);
            })
            .ToList();
        return JsonSerializer.Serialize(files, Options);
    }

    public static IReadOnlyList<StoredFileCoverage> Deserialize(string json) =>
        JsonSerializer.Deserialize<List<StoredFileCoverage>>(json, Options) ?? [];
}

/// <summary>Line numbers as ranges: 3, 4, 5, 9 → "3–5, 9".</summary>
internal static class LineRanges
{
    public const int MaxRanges = 20;

    public static string Format(IEnumerable<int> lines)
    {
        var ranges = new List<string>();
        var sorted = lines.Distinct().Order().ToList();
        var extra = 0;
        for (var i = 0; i < sorted.Count;)
        {
            var start = sorted[i];
            var end = start;
            while (++i < sorted.Count && sorted[i] == end + 1)
            {
                end = sorted[i];
            }

            if (ranges.Count < MaxRanges)
            {
                ranges.Add(start == end
                    ? start.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{start}–{end}"));
            }
            else
            {
                extra++;
            }
        }

        return string.Join(", ", ranges) + (extra > 0 ? $", … ({extra} more)" : string.Empty);
    }
}
