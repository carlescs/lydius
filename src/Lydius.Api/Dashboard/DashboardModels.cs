using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Api.Dashboard;

// Read models for the dashboard. They are API-only (the CLI never sees them).

/// <param name="MergeRequestId">The merge (pull) request the scan was for; null for branch scans.</param>
/// <param name="TargetBranch">That request's target branch.</param>
public sealed record AnalysisSummary(
    Guid Id,
    Guid BranchId,
    string BranchName,
    string CommitSha,
    DateTimeOffset CreatedAt,
    GateStatus Gate,
    string GateReason,
    int NewIssues,
    int ExistingIssues,
    int FixedIssues,
    Guid? BaselineAnalysisId,
    string? MergeRequestId = null,
    string? TargetBranch = null);

public sealed record ProjectSummary(
    Guid Id,
    string Name,
    string? RepoUrl,
    string MainBranch,
    DateTimeOffset CreatedAt,
    int BranchCount,
    AnalysisSummary? LatestMainAnalysis);

public sealed record BranchSummary(Guid Id, string Name, bool IsMain, int AnalysisCount, AnalysisSummary? LatestAnalysis);

public sealed record ProjectDetail(
    Guid Id,
    string Name,
    string? RepoUrl,
    string MainBranch,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BranchSummary> Branches,
    IReadOnlyList<string> DisabledRules);

public sealed record AnalysisDetail(
    AnalysisSummary Analysis,
    Guid ProjectId,
    string ProjectName,
    string? BaselineBranch,
    string? BaselineCommitSha);

public sealed record FindingItem(
    long Id,
    string Fingerprint,
    string RuleId,
    FindingKind Kind,
    Severity Severity,
    string FilePath,
    int? Line,
    string Message,
    string? HelpUri,
    bool IsNew);

/// <summary>One finding with the code around it, for its page in the dashboard.</summary>
/// <param name="EndLine">Last line when the finding spans several.</param>
/// <param name="Snippet">Null when the finding has no line or the CLI uploaded no code.</param>
/// <param name="DependencyPaths">
/// For a vulnerable dependency, how it gets into the project: paths from a direct dependency (or local
/// project) to the vulnerable package, shortest first. Empty for other findings and older CLIs.
/// </param>
public sealed record FindingDetail(
    FindingItem Finding,
    int? EndLine,
    CodeSnippet? Snippet,
    IReadOnlyList<IReadOnlyList<PackageRef>> DependencyPaths,
    AnalysisSummary Analysis,
    Guid ProjectId,
    string ProjectName);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record SeverityCount(Severity Severity, int Count);

public sealed record RuleCount(string RuleId, int Count);

/// <summary>Counts over all of an analysis's findings, regardless of the current filter, to build filter controls.</summary>
public sealed record FindingFacets(IReadOnlyList<SeverityCount> Severities, IReadOnlyList<RuleCount> Rules, int NewCount, int Total);

public sealed record FindingsPage(IReadOnlyList<FindingItem> Items, int Total, int Page, int PageSize, FindingFacets Facets);

/// <summary>An advisory affecting a dependency: one SCA finding of the same analysis.</summary>
public sealed record DependencyAdvisory(string Id, Severity Severity, long FindingId);

/// <summary>One dependency of an analysis.</summary>
/// <param name="DependsOn">Ids of the dependencies (of the same lockfile) this one depends on.</param>
/// <param name="Advisories">Advisories that affect this package and version, most severe first.</param>
public sealed record DependencyItem(
    long Id,
    Ecosystem Ecosystem,
    string Name,
    string Version,
    bool IsDirect,
    string ManifestPath,
    IReadOnlyList<long> DependsOn,
    IReadOnlyList<DependencyAdvisory> Advisories);

/// <summary>
/// <c>GET /api/analyses/{id}/dependencies</c>: all dependencies of an analysis, ordered by lockfile and name.
/// <paramref name="HasGraph"/> is false when the CLI uploaded no links between them (older CLIs), so no tree can be drawn.
/// </summary>
public sealed record DependencyList(IReadOnlyList<DependencyItem> Items, bool HasGraph);
