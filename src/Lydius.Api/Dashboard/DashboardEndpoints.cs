using System.Linq.Expressions;
using Lydius.Api.Analyses;
using Lydius.Api.Auth;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>Read-only endpoints for the dashboard, for signed-in users or the admin key (ADR 0015).</summary>
internal static class DashboardEndpoints
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;

    private static readonly Expression<Func<Analysis, AnalysisSummary>> ToSummary = a => new AnalysisSummary(
        a.Id, a.BranchId, a.Branch!.Name, a.CommitSha, a.CreatedAt, a.GateStatus, a.GateReason,
        a.NewIssues, a.ExistingIssues, a.FixedIssues, a.BaselineAnalysisId);

    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("").RequireAuthorization(LydiusAuthentication.ReaderPolicy);

        api.MapGet("/projects", async (LydiusDbContext db, CancellationToken ct) =>
            await db.Projects
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new ProjectSummary(
                    p.Id,
                    p.Name,
                    p.RepoUrl,
                    p.MainBranch,
                    p.CreatedAt,
                    p.Branches.Count,
                    db.Analyses
                        .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.IsMain)
                        .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                        .Select(ToSummary)
                        .FirstOrDefault()))
                .ToListAsync(ct));

        // The rules a scan can run; projects turn them off one by one (ADR 0020).
        api.MapGet("/rules", () => RuleCatalog.All);

        api.MapGet("/projects/{id:guid}", async (Guid id, LydiusDbContext db, CancellationToken ct) =>
        {
            var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
            if (project is null)
            {
                return Results.NotFound();
            }

            var branches = await db.Branches
                .AsNoTracking()
                .Where(b => b.ProjectId == id)
                .Select(b => new
                {
                    b.Id,
                    b.Name,
                    b.IsMain,
                    Count = db.Analyses.Count(a => a.BranchId == b.Id),
                    Latest = db.Analyses
                        .Where(a => a.BranchId == b.Id)
                        .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                        .Select(ToSummary)
                        .FirstOrDefault(),
                })
                .ToListAsync(ct);

            // Main first, then most recently analyzed.
            var ordered = branches
                .OrderByDescending(b => b.IsMain)
                .ThenByDescending(b => b.Latest?.CreatedAt)
                .ThenBy(b => b.Name, StringComparer.Ordinal)
                .Select(b => new BranchSummary(b.Id, b.Name, b.IsMain, b.Count, b.Latest))
                .ToList();

            return Results.Ok(new ProjectDetail(project.Id, project.Name, project.RepoUrl, project.MainBranch, project.CreatedAt, ordered, project.DisabledRules));
        });

        api.MapGet("/branches/{id:guid}/analyses", async (Guid id, int? page, int? pageSize, LydiusDbContext db, CancellationToken ct) =>
        {
            if (!await db.Branches.AnyAsync(b => b.Id == id, ct))
            {
                return Results.NotFound();
            }

            var (pageNumber, size) = Paging(page, pageSize);
            var query = db.Analyses.AsNoTracking().Where(a => a.BranchId == id);
            var items = await query
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Skip((pageNumber - 1) * size).Take(size)
                .Select(ToSummary)
                .ToListAsync(ct);
            return Results.Ok(new PagedResult<AnalysisSummary>(items, await query.CountAsync(ct), pageNumber, size));
        });

        api.MapGet("/analyses/{id:guid}", async (Guid id, LydiusDbContext db, CancellationToken ct) =>
        {
            var detail = await db.Analyses
                .AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => new
                {
                    Summary = new AnalysisSummary(
                        a.Id, a.BranchId, a.Branch!.Name, a.CommitSha, a.CreatedAt, a.GateStatus, a.GateReason,
                        a.NewIssues, a.ExistingIssues, a.FixedIssues, a.BaselineAnalysisId),
                    a.Branch.ProjectId,
                    ProjectName = a.Branch.Project!.Name,
                    Baseline = db.Analyses
                        .Where(b => b.Id == a.BaselineAnalysisId)
                        .Select(b => new { BranchName = b.Branch!.Name, b.CommitSha })
                        .FirstOrDefault(),
                })
                .SingleOrDefaultAsync(ct);

            return detail is null
                ? Results.NotFound()
                : Results.Ok(new AnalysisDetail(
                    detail.Summary, detail.ProjectId, detail.ProjectName, detail.Baseline?.BranchName, detail.Baseline?.CommitSha));
        });

        api.MapGet("/analyses/{id:guid}/findings", async (
            Guid id,
            [AsParameters] FindingFilter filter,
            LydiusDbContext db,
            CancellationToken ct) =>
        {
            if (!await db.Analyses.AnyAsync(a => a.Id == id, ct))
            {
                return Results.NotFound();
            }

            var all = db.Findings.AsNoTracking().Where(f => f.AnalysisId == id);
            var query = all;
            if (filter.Severity is { Length: > 0 } severities)
            {
                query = query.Where(f => severities.Contains(f.Severity));
            }

            if (!string.IsNullOrWhiteSpace(filter.RuleId))
            {
                query = query.Where(f => f.RuleId == filter.RuleId);
            }

            if (filter.NewOnly == true)
            {
                query = query.Where(f => f.IsNew);
            }

            var (pageNumber, size) = Paging(filter.Page, filter.PageSize);

            // Severity is stored as text, so rank it explicitly: new first, then most severe.
            var items = await query
                .OrderByDescending(f => f.IsNew)
                .ThenByDescending(f => f.Severity == Severity.Critical ? 4
                    : f.Severity == Severity.High ? 3
                    : f.Severity == Severity.Medium ? 2
                    : f.Severity == Severity.Low ? 1 : 0)
                .ThenBy(f => f.FilePath).ThenBy(f => f.RuleId).ThenBy(f => f.Id)
                .Skip((pageNumber - 1) * size).Take(size)
                .Select(f => new FindingItem(f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.Message, f.HelpUri, f.IsNew))
                .ToListAsync(ct);

            var severityCounts = await all.GroupBy(f => f.Severity).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
            var ruleCounts = await all.GroupBy(f => f.RuleId).Select(g => new RuleCount(g.Key, g.Count())).ToListAsync(ct);
            var facets = new FindingFacets(
                [.. severityCounts.OrderByDescending(s => s.Key).Select(s => new SeverityCount(s.Key, s.Count))],
                [.. ruleCounts.OrderByDescending(r => r.Count).ThenBy(r => r.RuleId, StringComparer.Ordinal)],
                await all.CountAsync(f => f.IsNew, ct),
                severityCounts.Sum(s => s.Count));

            return Results.Ok(new FindingsPage(items, await query.CountAsync(ct), pageNumber, size, facets));
        });

        api.MapGet("/analyses/{id:guid}/findings/{findingId:long}", async (Guid id, long findingId, LydiusDbContext db, CancellationToken ct) =>
        {
            var detail = await db.Findings
                .AsNoTracking()
                .Where(f => f.Id == findingId && f.AnalysisId == id)
                .Select(f => new
                {
                    Item = new FindingItem(f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.Message, f.HelpUri, f.IsNew),
                    f.EndLine,
                    f.SnippetStartLine,
                    f.Snippet,
                    f.DependencyPaths,
                    Analysis = db.Analyses
                        .Where(a => a.Id == f.AnalysisId)
                        .Select(a => new
                        {
                            Summary = new AnalysisSummary(
                                a.Id, a.BranchId, a.Branch!.Name, a.CommitSha, a.CreatedAt, a.GateStatus, a.GateReason,
                                a.NewIssues, a.ExistingIssues, a.FixedIssues, a.BaselineAnalysisId),
                            a.Branch.ProjectId,
                            ProjectName = a.Branch.Project!.Name,
                        })
                        .Single(),
                })
                .SingleOrDefaultAsync(ct);

            return detail is null
                ? Results.NotFound()
                : Results.Ok(new FindingDetail(
                    detail.Item,
                    detail.EndLine,
                    detail is { Snippet: { } text, SnippetStartLine: { } start } ? new CodeSnippet(start, text) : null,
                    DependencyPathsJson.Deserialize(detail.DependencyPaths),
                    detail.Analysis.Summary,
                    detail.Analysis.ProjectId,
                    detail.Analysis.ProjectName));
        });

        return routes;
    }

    private static (int Page, int PageSize) Paging(int? page, int? pageSize) =>
        (Math.Max(1, page ?? 1), Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize));
}

/// <summary>Query string of <c>GET /api/analyses/{id}/findings</c>: <c>?severity=High&amp;severity=Critical&amp;ruleId=X&amp;newOnly=true&amp;page=2</c>.</summary>
internal sealed record FindingFilter(Severity[]? Severity, string? RuleId, bool? NewOnly, int? Page, int? PageSize);
