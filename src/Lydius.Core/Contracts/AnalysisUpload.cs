using System.Text.Json.Serialization;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Core.Contracts;

/// <summary>
/// Body of <c>POST /api/analyses</c>: the result of one scan. The project comes from the token.
/// Finding fields map one-to-one to a SARIF result (ruleId, level, message.text, physicalLocation, partialFingerprints).
/// </summary>
/// <param name="MergeRequest">
/// The merge (pull) request this scan is for, when CI runs it for one: the analysis is then compared with the
/// latest analysis of the request's target branch. Null for branch scans and from CLIs older than this field.
/// </param>
/// <param name="Coverage">The scan's code coverage (ADR 0051); null when the CLI found no report, and from older CLIs.</param>
/// <param name="ArchitectureMetrics">The scan's coupling and cohesion metrics; null when none were collected or from older CLIs.</param>
public sealed record AnalysisUploadRequest(
    string Branch,
    string CommitSha,
    IReadOnlyList<UploadedFinding> Findings,
    IReadOnlyList<UploadedDependency> Dependencies,
    MergeRequestRef? MergeRequest = null,
    UploadedCoverage? Coverage = null,
    UploadedArchitectureMetrics? ArchitectureMetrics = null)
{
    public const int MaxFindings = 50_000;
    public const int MaxDependencies = 50_000;
}

/// <summary>A merge request (GitLab) or pull request (GitHub, Azure DevOps) on the code host.</summary>
/// <param name="Id">The request's number on its host (GitLab IID, GitHub pull request number), as text.</param>
/// <param name="TargetBranch">The branch it merges into.</param>
/// <param name="Title">The request's title on its host, if known.</param>
/// <param name="Url">The request's web URL on its host, if known.</param>
public sealed record MergeRequestRef(string Id, string TargetBranch, string? Title = null, string? Url = null)
{
    public const int MaxIdLength = 100;
    public const int MaxTitleLength = 500;
    public const int MaxUrlLength = 2000;
}

/// <param name="EndLine">Last line of the finding when it spans several; null for one line or none.</param>
/// <param name="Snippet">
/// The lines around the finding, with secrets masked, for the dashboard. Null when the finding has no line,
/// or the scan ran with <c>--no-snippets</c> (and from CLIs older than this field).
/// </param>
/// <param name="DependencyPaths">
/// For a vulnerable dependency, how it gets into the project (see <see cref="Finding.DependencyPaths"/>).
/// Null for other findings and from CLIs older than this field.
/// </param>
/// <param name="Complexity">
/// For complexity findings, how the score was calculated. Null for other findings and older CLIs.
/// </param>
public sealed record UploadedFinding(
    string RuleId,
    FindingKind Kind,
    Severity Severity,
    string Message,
    string FilePath,
    int? Line,
    string Fingerprint,
    Uri? HelpUri,
    int? EndLine = null,
    CodeSnippet? Snippet = null,
    IReadOnlyList<IReadOnlyList<PackageRef>>? DependencyPaths = null,
    ComplexityBreakdown? Complexity = null,
    bool IsSecurityHotspot = false,
    bool IsCodeSmell = false)
{
    public static UploadedFinding From(Finding finding) => From(finding, null);

    public static UploadedFinding From(Finding finding, CodeSnippet? snippet)
    {
        ArgumentNullException.ThrowIfNull(finding);
        var (start, end) = (finding.Location.StartLine, finding.Location.EndLine);
        return new(
            finding.RuleId,
            finding.Kind,
            finding.Severity,
            finding.Message,
            finding.Location.FilePath,
            start,
            finding.Fingerprint.Value,
            finding.HelpUri,
            end > start ? end : null,
            snippet,
            finding.DependencyPaths.Count > 0 ? finding.DependencyPaths : null,
            finding.Complexity,
            finding.IsSecurityHotspot,
            finding.IsCodeSmell);
    }
}

/// <summary>Consecutive lines of a source file, starting at line <paramref name="StartLine"/> (1-based).</summary>
public sealed record CodeSnippet(int StartLine, string Text)
{
    /// <summary>Longest snippet text the server accepts, in characters.</summary>
    public const int MaxLength = 64_000;
}

/// <param name="DependsOn">
/// The packages this one depends on, each also listed as a dependency of the same lockfile, for the
/// dashboard's dependency tree. Null from CLIs older than this field.
/// </param>
public sealed record UploadedDependency(
    Ecosystem Ecosystem,
    string Name,
    string Version,
    bool IsDirect,
    string ManifestPath,
    IReadOnlyList<PackageRef>? DependsOn = null)
{
    /// <summary>Most packages one dependency may refer to.</summary>
    public const int MaxDependsOn = 1000;

    public static UploadedDependency From(Dependency dependency)
    {
        ArgumentNullException.ThrowIfNull(dependency);
        return new(dependency.Ecosystem, dependency.Name, dependency.Version, dependency.IsDirect, dependency.ManifestPath, dependency.DependsOn);
    }
}

[JsonConverter(typeof(JsonStringEnumConverter<GateStatus>))]
public enum GateStatus
{
    Passed,
    Failed,
}

/// <summary>Response of <c>POST /api/analyses</c>.</summary>
/// <param name="BaselineAnalysisId">Analysis this one was compared with; null on a branch's (and project's) first scan.</param>
/// <param name="BaselineBranch">
/// Branch of the baseline: the merge request's target branch; otherwise the same branch, or the main branch for a new branch.
/// </param>
/// <param name="NewIssues">New issues, not counting dismissed ones (ADR 0033).</param>
/// <param name="ExistingIssues">Issues also in the baseline, not counting dismissed ones.</param>
/// <param name="NewFingerprints">Fingerprints of findings not present in the baseline, leaving out dismissed ones: they get no annotations or line comments.</param>
/// <param name="AnalysisUrl">The analysis in the dashboard.</param>
/// <param name="Summary">GitHub-flavored Markdown summary (gate, new and fixed issues), for pull request comments and check runs.</param>
/// <param name="DismissedIssues">Issues this scan reports that are dismissed as false positive or won't fix; absent from older servers.</param>
/// <param name="FixedCode">
/// The baseline's findings this scan fixed that have code, with that code, so the CLI can upload what fixed them
/// (ADR 0041); at most <see cref="FixedFindingCode.MaxFixes"/>. Null from older servers.
/// </param>
/// <param name="Coverage">The analysis's coverage counts (ADR 0051); null when it uploaded none, and from older servers.</param>
/// <param name="AdvisoryNewIssues">Of <paramref name="NewIssues"/>, the dependency advisories (ADR 0057); the rest are code issues and security hotspots.</param>
/// <param name="AdvisoryExistingIssues">Of <paramref name="ExistingIssues"/>, the dependency advisories.</param>
/// <param name="HotspotNewIssues">Of <paramref name="NewIssues"/>, the security hotspots.</param>
/// <param name="HotspotExistingIssues">Of <paramref name="ExistingIssues"/>, the security hotspots.</param>
public sealed record AnalysisUploadResponse(
    Guid AnalysisId,
    string Project,
    string Branch,
    Guid? BaselineAnalysisId,
    string? BaselineBranch,
    string? BaselineCommitSha,
    GateStatus Gate,
    string GateReason,
    int NewIssues,
    int ExistingIssues,
    int FixedIssues,
    IReadOnlyList<string> NewFingerprints,
    Uri? AnalysisUrl,
    string Summary,
    int DismissedIssues = 0,
    IReadOnlyList<FixedFindingCode>? FixedCode = null,
    CoverageTotals? Coverage = null,
    int AdvisoryNewIssues = 0,
    int AdvisoryExistingIssues = 0,
    ArchitectureMetricsSummary? ArchitectureMetrics = null,
    int HotspotNewIssues = 0,
    int HotspotExistingIssues = 0,
    int CodeSmellNewIssues = 0,
    int CodeSmellExistingIssues = 0);
