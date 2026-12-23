using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Issues;

/// <summary>Filters of a project issue list.</summary>
/// <param name="Branch">Branch name; null for the project's main branch.</param>
/// <param name="PathPrefix">Start of the file path, e.g. <c>src/Api/</c>.</param>
internal sealed record IssueQuery(
    string? Branch = null,
    IReadOnlyCollection<Severity>? Severities = null,
    IReadOnlyCollection<FindingKind>? Kinds = null,
    string? RuleId = null,
    string? PathPrefix = null,
    bool NewOnly = false,
    int? Page = null,
    int? PageSize = null);

/// <summary>
/// The open issues of one project, whoever asks: a branch's open issues are the findings of its latest analysis,
/// less those dismissed as false positive or won't fix (ADR 0032). Callers check that the caller may read the project:
/// the project token endpoints and the MCP tools (ADR 0030, ADR 0031).
/// </summary>
internal sealed class IssueQueryService(LydiusDbContext db, IRuleRegistry rules)
{
    /// <summary>The branch's open issues; null when the project or the branch has no analysis yet.</summary>
    public async Task<ProjectIssuesResponse?> ListAsync(Guid projectId, IssueQuery query, Uri dashboardUrl, CancellationToken ct)
    {
        var branchName = query.Branch;
        if (string.IsNullOrWhiteSpace(branchName))
        {
            branchName = await db.Projects.Where(p => p.Id == projectId).Select(p => p.MainBranch).SingleOrDefaultAsync(ct);
            if (branchName is null)
            {
                return null;
            }
        }

        var analysis = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Branch!.ProjectId == projectId && a.Branch.Name == branchName)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Select(a => new AnalysisRow(a.Id, a.BranchId, a.Branch!.Name, a.CommitSha, a.CreatedAt, a.GateStatus, a.GateReason, a.MergeRequestId))
            .FirstOrDefaultAsync(ct);
        if (analysis is null)
        {
            return null;
        }

        var (page, size) = FindingQueries.Paging(query.Page, query.PageSize, ProjectIssuesResponse.DefaultPageSize, ProjectIssuesResponse.MaxPageSize);
        var findings = Open(analysis)
            .Matching(new FindingCriteria(query.Severities, query.Kinds, query.RuleId, query.PathPrefix, query.NewOnly));
        var rows = await findings
            .NewAndSevereFirst()
            .Skip((page - 1) * size).Take(size)
            .Select(f => new ProjectIssue(f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.EndLine, f.Message, f.HelpUri, f.IsNew))
            .ToListAsync(ct);
        var items = rows.Select(i => i with { HelpUri = i.HelpUri ?? rules.DefaultHelpUri(i.Kind, i.RuleId) }).ToList();

        return new ProjectIssuesResponse(analysis.ToContract(dashboardUrl), items, await findings.CountAsync(ct), page, size);
    }

    /// <summary>One finding of any of the project's analyses, with its code; null when the project has no such finding.</summary>
    public async Task<ProjectIssueDetail?> GetAsync(Guid projectId, long findingId, Uri dashboardUrl, CancellationToken ct)
    {
        var detail = await db.Findings
            .AsNoTracking()
            .Where(f => f.Id == findingId)
            .Join(
                db.Analyses.Where(a => a.Branch!.ProjectId == projectId),
                f => f.AnalysisId,
                a => a.Id,
                (f, a) => new
                {
                    Issue = new ProjectIssue(f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.EndLine, f.Message, f.HelpUri, f.IsNew),
                    f.SnippetStartLine,
                    Snippet = f.SnippetBlob != null ? f.SnippetBlob.Content : null,
                    DependencyPaths = f.DependencyPathsBlob != null ? f.DependencyPathsBlob.Content : null,
                    Complexity = f.ComplexityBlob != null ? f.ComplexityBlob.Content : null,
                    Dismissal = db.Issues
                        .Where(i => i.BranchId == a.BranchId && i.Fingerprint == f.Fingerprint)
                        .Select(i => new DismissalRow(i.Status, i.DismissalComment, i.DismissedBy, i.DismissedAt))
                        .FirstOrDefault(),
                    Analysis = new AnalysisRow(a.Id, a.BranchId, a.Branch!.Name, a.CommitSha, a.CreatedAt, a.GateStatus, a.GateReason, a.MergeRequestId),
                })
            .SingleOrDefaultAsync(ct);

        if (detail is null)
        {
            return null;
        }

        return new ProjectIssueDetail(
            detail.Issue with { HelpUri = detail.Issue.HelpUri ?? rules.DefaultHelpUri(detail.Issue.Kind, detail.Issue.RuleId) },
            detail is { Snippet: { } text, SnippetStartLine: { } start } ? new CodeSnippet(start, text) : null,
            DependencyPathsJson.Deserialize(detail.DependencyPaths),
            detail.Analysis.ToContract(dashboardUrl),
            new Uri(dashboardUrl, $"analyses/{detail.Analysis.Id}/findings/{detail.Issue.Id}"),
            detail.Dismissal?.ToContract(),
            ComplexityJson.Deserialize(detail.Complexity));
    }

    private IQueryable<FindingRecord> Open(AnalysisRow analysis) =>
        db.Findings
            .AsNoTracking()
            .Where(f => f.AnalysisId == analysis.Id)
            .Where(f => !db.Issues.Any(i => i.BranchId == analysis.BranchId
                && i.Fingerprint == f.Fingerprint
                && (i.Status == IssueStatus.FalsePositive || i.Status == IssueStatus.WontFix)));

    private sealed record AnalysisRow(
        Guid Id, Guid BranchId, string Branch, string CommitSha, DateTimeOffset CreatedAt, GateStatus Gate, string GateReason, string? MergeRequestId)
    {
        public ProjectIssueAnalysis ToContract(Uri dashboardUrl) =>
            new(Id, Branch, CommitSha, CreatedAt, Gate, GateReason, MergeRequestId, new Uri(dashboardUrl, $"analyses/{Id}"));
    }
}
