using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.Reporting;

/// <summary>A scan's outcome, as reported to the CI it runs in, and where the reporting itself is logged.</summary>
/// <param name="ScanRoot">The scanned directory; finding paths are relative to it.</param>
/// <param name="Commit">The commit reported on.</param>
internal sealed record CiReport(
    string ScanRoot,
    string Commit,
    IReadOnlyList<Finding> Findings,
    AnalysisUploadResponse Result,
    TextWriter Output,
    TextWriter Error);
