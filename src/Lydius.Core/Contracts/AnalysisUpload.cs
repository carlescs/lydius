using System.Text.Json.Serialization;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Core.Contracts;

/// <summary>
/// Body of <c>POST /api/analyses</c>: the result of one scan. The project comes from the token.
/// Finding fields map one-to-one to a SARIF result (ruleId, level, message.text, physicalLocation, partialFingerprints).
/// </summary>
public sealed record AnalysisUploadRequest(
    string Branch,
    string CommitSha,
    IReadOnlyList<UploadedFinding> Findings,
    IReadOnlyList<UploadedDependency> Dependencies)
{
    public const int MaxFindings = 50_000;
    public const int MaxDependencies = 50_000;
}

public sealed record UploadedFinding(
    string RuleId,
    FindingKind Kind,
    Severity Severity,
    string Message,
    string FilePath,
    int? Line,
    string Fingerprint,
    Uri? HelpUri)
{
    public static UploadedFinding From(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);
        return new(
            finding.RuleId,
            finding.Kind,
            finding.Severity,
            finding.Message,
            finding.Location.FilePath,
            finding.Location.StartLine,
            finding.Fingerprint.Value,
            finding.HelpUri);
    }
}

public sealed record UploadedDependency(Ecosystem Ecosystem, string Name, string Version, bool IsDirect, string ManifestPath)
{
    public static UploadedDependency From(Dependency dependency)
    {
        ArgumentNullException.ThrowIfNull(dependency);
        return new(dependency.Ecosystem, dependency.Name, dependency.Version, dependency.IsDirect, dependency.ManifestPath);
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
/// <param name="BaselineBranch">Branch of the baseline: the same branch, or the main branch for a new branch.</param>
/// <param name="NewFingerprints">Fingerprints of findings not present in the baseline.</param>
/// <param name="AnalysisUrl">The analysis in the dashboard.</param>
/// <param name="Summary">GitHub-flavored Markdown summary (gate, new and fixed issues), for pull request comments and check runs.</param>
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
    string Summary);
