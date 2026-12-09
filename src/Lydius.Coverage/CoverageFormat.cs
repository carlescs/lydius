namespace Lydius.Coverage;

/// <summary>The coverage report formats Lydius reads.</summary>
public enum CoverageFormat
{
    /// <summary>Cobertura XML: coverlet, ReportGenerator, Istanbul (<c>cobertura</c> reporter), Python coverage.py, gcovr, JaCoCo converters.</summary>
    Cobertura,

    /// <summary>LCOV tracefiles (<c>lcov.info</c>): Istanbul/nyc, Jest, Vitest, Karma, c8, gcov/lcov, coverlet.</summary>
    Lcov,

    /// <summary>OpenCover XML: OpenCover and coverlet (<c>opencover</c> format).</summary>
    OpenCover,
}

/// <summary>One report as parsed, before its paths are matched to the repository.</summary>
/// <param name="SourceRoots">Folders the report's relative paths start from (Cobertura's <c>&lt;sources&gt;</c>).</param>
internal sealed record ParsedReport(CoverageFormat Format, IReadOnlyList<string> SourceRoots, IReadOnlyList<FileCoverage> Files);
