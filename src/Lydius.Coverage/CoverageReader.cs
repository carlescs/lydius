using System.Xml;
using Lydius.Core.Analysis;
using Lydius.Coverage.Parsers;

namespace Lydius.Coverage;

/// <summary>One report that was read.</summary>
/// <param name="Path">The report, relative to the repository root when inside it.</param>
/// <param name="Files">Files of the report matched to repository files.</param>
/// <param name="Unmatched">Files of the report that matched no repository file (or were excluded).</param>
public sealed record CoverageReportRead(string Path, CoverageFormat Format, int Files, int Unmatched);

/// <summary>The coverage of a scan: every report merged, by repository file.</summary>
/// <param name="Files">Files with at least one coverable line, by path relative to the root, sorted.</param>
/// <param name="Reports">The reports that were read.</param>
/// <param name="Problems">Reports that could not be read, and why.</param>
public sealed record CoverageResult(IReadOnlyList<FileCoverage> Files, IReadOnlyList<CoverageReportRead> Reports, IReadOnlyList<string> Problems)
{
    public int CoverableLines => Files.Sum(f => f.CoverableLines);

    public int CoveredLines => Files.Sum(f => f.CoveredLines);

    public int Branches => Files.Sum(f => f.Branches);

    public int CoveredBranches => Files.Sum(f => f.CoveredBranches);
}

/// <summary>
/// Reads coverage reports (Cobertura, LCOV, OpenCover; told apart by content), matches their files to the
/// repository's and merges them. Files that are not in the repository, are excluded (<c>--exclude</c>, <c>.gitignore</c>)
/// or are generated outside it (<c>obj/</c>) are left out.
/// </summary>
public static class CoverageReader
{
    public static async Task<CoverageResult> ReadAsync(
        Workspace workspace, AnalyzerOptions options, IReadOnlyList<string> reports, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(reports);
        var problems = new List<string>();
        var read = new List<CoverageReportRead>();
        var merged = new SortedDictionary<string, FileCoverage>(StringComparer.Ordinal);
        if (reports.Count == 0)
        {
            return new CoverageResult([], read, problems);
        }

        var repositoryFiles = await Task.Run(() => workspace.EnumerateFiles(options).Select(workspace.GetRelativePath).ToList(), ct);
        var resolver = new CoveragePathResolver(workspace.RootPath, repositoryFiles);

        foreach (var report in reports)
        {
            ct.ThrowIfCancellationRequested();
            var shownPath = ShownPath(workspace, report);
            ParsedReport parsed;
            try
            {
                parsed = await Task.Run(() => Parse(report), ct);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or CoverageFormatException)
            {
                problems.Add($"{shownPath}: {ex.Message}");
                continue;
            }

            var directory = Path.GetDirectoryName(Path.GetFullPath(report)) ?? workspace.RootPath;
            int matched = 0, unmatched = 0;
            foreach (var file in parsed.Files.Where(f => f.CoverableLines > 0))
            {
                if (resolver.Resolve(file.Path, directory, parsed.SourceRoots) is not { } path)
                {
                    unmatched++;
                    continue;
                }

                matched++;
                if (!merged.TryGetValue(path, out var target))
                {
                    merged[path] = target = new FileCoverage(path);
                }

                target.Add(file);
            }

            read.Add(new CoverageReportRead(shownPath, parsed.Format, matched, unmatched));
        }

        return new CoverageResult([.. merged.Values], read, problems);
    }

    /// <summary>Parses one report in whichever format its content shows.</summary>
    internal static ParsedReport Parse(string report)
    {
        using var stream = File.OpenRead(report);
        return CoverageFormatDetector.Detect(stream) switch
        {
            CoverageFormat.Cobertura => CoberturaParser.Parse(stream),
            CoverageFormat.OpenCover => OpenCoverParser.Parse(stream),
            CoverageFormat.Lcov => ParseLcov(stream),
            _ => throw new CoverageFormatException("not a coverage report Lydius reads (Cobertura, LCOV or OpenCover)."),
        };

        static ParsedReport ParseLcov(Stream stream)
        {
            using var text = new StreamReader(stream, leaveOpen: true);
            return LcovParser.Parse(text);
        }
    }

    private static string ShownPath(Workspace workspace, string report)
    {
        var relative = workspace.GetRelativePath(Path.GetFullPath(report));
        return relative.StartsWith("../", StringComparison.Ordinal) ? report : relative;
    }
}
