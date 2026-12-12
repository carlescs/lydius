using Lydius.Core.Analysis;

namespace Lydius.Coverage;

/// <summary>
/// Finds the coverage reports of a scan: those that <c>--coverage</c> names (files or globs), or, without it, the files
/// with the names test tools give their reports, anywhere in the repository. Reports are usually git-ignored build output,
/// so <c>.gitignore</c> does not apply; <c>.git</c> and <c>node_modules</c> are never searched.
/// </summary>
public static class CoverageReportFinder
{
    /// <summary>Report names that coverlet, ReportGenerator, Istanbul, Jest, Vitest, Karma, c8 and coverage.py use.</summary>
    public static IReadOnlySet<string> WellKnownNames { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "coverage.cobertura.xml",
        "cobertura-coverage.xml",
        "cobertura.xml",
        "coverage.opencover.xml",
        "opencover.xml",
        "lcov.info",
        "coverage.lcov",
    };

    /// <summary>The well-known reports in the repository, sorted, leaving out <see cref="AnalyzerOptions.Exclude"/> globs.</summary>
    public static IReadOnlyList<string> Discover(Workspace workspace, AnalyzerOptions options) =>
        ReportFiles.Discover(workspace, options, WellKnownNames);

    /// <summary>
    /// The reports the patterns name: each a file (absolute, or relative to the root) or a glob relative to the root
    /// (<c>**/TestResults/**/*.xml</c>). Patterns that match nothing are returned in <paramref name="unmatched"/>.
    /// </summary>
    public static IReadOnlyList<string> Find(Workspace workspace, IReadOnlyList<string> patterns, out IReadOnlyList<string> unmatched) =>
        ReportFiles.Find(workspace, patterns, out unmatched);
}
