using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Api.Dashboard;

// Read models for the dashboard. They are API-only (the CLI never sees them).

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
    Guid? BaselineAnalysisId);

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
    IReadOnlyList<BranchSummary> Branches);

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

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record SeverityCount(Severity Severity, int Count);

public sealed record RuleCount(string RuleId, int Count);

/// <summary>Counts over all of an analysis's findings, regardless of the current filter, to build filter controls.</summary>
public sealed record FindingFacets(IReadOnlyList<SeverityCount> Severities, IReadOnlyList<RuleCount> Rules, int NewCount, int Total);

public sealed record FindingsPage(IReadOnlyList<FindingItem> Items, int Total, int Page, int PageSize, FindingFacets Facets);
