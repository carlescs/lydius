using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Core.Contracts;

// Read access for project tokens (ADR 0030): the issues of the token's own project, for the CLI's `lydius issues`
// and for tools that fix them. The same query will back an MCP endpoint later.

/// <summary>The analysis whose findings a project issue list shows: the latest of the branch.</summary>
/// <param name="MergeRequestId">The merge (pull) request the scan was for; null for branch scans.</param>
/// <param name="Url">The analysis in the dashboard.</param>
public sealed record ProjectIssueAnalysis(
    Guid Id,
    string Branch,
    string CommitSha,
    DateTimeOffset CreatedAt,
    GateStatus Gate,
    string GateReason,
    string? MergeRequestId,
    Uri Url);

/// <summary>One open issue: a finding of the branch's latest analysis.</summary>
/// <param name="Id">The finding's id, for <c>GET /api/project/issues/{id}</c>.</param>
/// <param name="EndLine">Last line when the finding spans several.</param>
/// <param name="IsNew">Not reported by the analysis it was compared with.</param>
public sealed record ProjectIssue(
    long Id,
    string Fingerprint,
    string RuleId,
    FindingKind Kind,
    Severity Severity,
    string FilePath,
    int? Line,
    int? EndLine,
    string Message,
    string? HelpUri,
    bool IsNew);

/// <summary>
/// Response of <c>GET /api/project/issues</c>: the open issues of a branch (the project's main branch by default),
/// most severe first.
/// </summary>
public sealed record ProjectIssuesResponse(
    ProjectIssueAnalysis Analysis,
    IReadOnlyList<ProjectIssue> Items,
    int Total,
    int Page,
    int PageSize)
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;
}

/// <summary>Response of <c>GET /api/project/issues/{id}</c>: one issue with the code around it.</summary>
/// <param name="Snippet">The lines around the finding as the CLI uploaded them (secrets masked); null without a line or code.</param>
/// <param name="DependencyPaths">For a vulnerable dependency, how it gets into the project; empty for other findings.</param>
/// <param name="Analysis">The analysis that reported it.</param>
/// <param name="Url">The finding's page in the dashboard.</param>
/// <param name="Dismissal">Set when the issue is dismissed as a false positive or won't fix (ADR 0032).</param>
/// <param name="Complexity">For cyclomatic complexity findings, how the score was calculated.</param>
public sealed record ProjectIssueDetail(
    ProjectIssue Issue,
    CodeSnippet? Snippet,
    IReadOnlyList<IReadOnlyList<PackageRef>> DependencyPaths,
    ProjectIssueAnalysis Analysis,
    Uri Url,
    IssueDismissal? Dismissal = null,
    ComplexityBreakdown? Complexity = null);
