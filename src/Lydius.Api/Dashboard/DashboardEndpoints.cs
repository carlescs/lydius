using System.Linq.Expressions;
using Lydius.Api.Analyses;
using Lydius.Api.Auth;
using Lydius.Api.Dependencies;
using Lydius.Api.Issues;
using Lydius.Api.Settings;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>Read-only endpoints for the dashboard, for signed-in users or the admin key (ADR 0015).</summary>
internal static class DashboardEndpoints
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;

    private static readonly IssueStatus[] Dismissed = [IssueStatus.FalsePositive, IssueStatus.WontFix];

    private const int ProjectTrendLength = 10;

    internal static readonly Expression<Func<Analysis, AnalysisSummary>> ToSummary = a => new AnalysisSummary(
        a.Id, a.BranchId, a.Branch!.Name, a.CommitSha, a.CreatedAt, a.GateStatus, a.GateReason,
        a.NewIssues, a.ExistingIssues, a.FixedIssues, a.BaselineAnalysisId, a.MergeRequestId, a.TargetBranch, a.DismissedIssues,
        a.MergeRequestTitle, a.MergeRequestUrl,
        AnalysisSummary.CoverageOf(new AnalysisSummary.CoverageColumns { Lines = a.CoverableLines, Covered = a.CoveredLines, Branches = a.CoverableBranches, CoveredBranches = a.CoveredBranches, NewLines = a.NewCoverableLines, NewCovered = a.NewCoveredLines, NewBranches = a.NewCoverableBranches, NewCoveredBranches = a.NewCoveredBranches }),
        a.AdvisoryNewIssues, a.AdvisoryExistingIssues,
        AnalysisSummary.ArchitectureOf(new AnalysisSummary.ArchitectureColumns { Modules = a.ArchitectureModuleCount, Types = a.ArchitectureTypeCount, AvgInstability = a.ArchitectureAvgInstability, AvgDistance = a.ArchitectureAvgDistance, MaxDistance = a.ArchitectureMaxDistance, MaxCoupling = a.ArchitectureMaxCoupling, MaxLcom4 = a.ArchitectureMaxLcom4, LowCohesionTypes = a.ArchitectureLowCohesionTypes }),
        a.GateFailures,
        a.HotspotNewIssues, a.HotspotExistingIssues,
        a.CodeSmellNewIssues, a.CodeSmellExistingIssues);

    internal static AnalysisSummary SummaryOf(Analysis a, string branchName) => new(
        a.Id, a.BranchId, branchName, a.CommitSha, a.CreatedAt, a.GateStatus, a.GateReason,
        a.NewIssues, a.ExistingIssues, a.FixedIssues, a.BaselineAnalysisId, a.MergeRequestId, a.TargetBranch, a.DismissedIssues,
        a.MergeRequestTitle, a.MergeRequestUrl,
        AnalysisCoverage.Totals(a),
        a.AdvisoryNewIssues, a.AdvisoryExistingIssues,
        AnalysisSummary.ArchitectureOf(new AnalysisSummary.ArchitectureColumns
        {
            Modules = a.ArchitectureModuleCount,
            Types = a.ArchitectureTypeCount,
            AvgInstability = a.ArchitectureAvgInstability,
            AvgDistance = a.ArchitectureAvgDistance,
            MaxDistance = a.ArchitectureMaxDistance,
            MaxCoupling = a.ArchitectureMaxCoupling,
            MaxLcom4 = a.ArchitectureMaxLcom4,
            LowCohesionTypes = a.ArchitectureLowCohesionTypes,
        }),
        a.GateFailures,
        a.HotspotNewIssues, a.HotspotExistingIssues,
        a.CodeSmellNewIssues, a.CodeSmellExistingIssues);

    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("").RequireAuthorization(LydiusAuthentication.ReaderPolicy);

        api.MapGet("/projects", ListProjectsAsync);

        // The rules a scan can run; projects turn them off one by one (ADR 0020).
        api.MapGet("/rules", (IRuleRegistry rules) => rules.All);

        api.MapGet("/projects/{id:guid}", GetProjectAsync);

        api.MapGet("/projects/{id:guid}/merge-requests", ListMergeRequestsAsync);

        api.MapGet("/projects/{id:guid}/merge-requests/{mergeRequestId}", GetMergeRequestAsync);

        api.MapGet("/projects/{id:guid}/merge-requests/{mergeRequestId}/analyses", ListMergeRequestAnalysesAsync);

        api.MapGet("/branches/{id:guid}/analyses", ListBranchAnalysesAsync);

        api.MapGet("/analyses/{id:guid}", GetAnalysisAsync);

        api.MapGet("/analyses/{id:guid}/findings", ListFindingsAsync);

        // Findings of the baseline whose fingerprint this analysis no longer reports: what it fixed. They belong
        // to the baseline analysis; their fix pages show the code as it was and as it is now (ADR 0041). Rules the project turned off are left
        // out, as the upload left them out of the fixed count (ADR 0020).
        api.MapGet("/analyses/{id:guid}/fixed", ListFixedAsync);

        // One fixed finding: the code as the baseline's scan saw it, and what the fixing scan found in its place (ADR 0041).
        api.MapGet("/analyses/{id:guid}/fixed/{findingId:long}", GetFixedAsync);

        api.MapGet("/analyses/{id:guid}/findings/{findingId:long}", GetFindingAsync);

        // Its place in a filtered list, and the findings before and after it (ADR 0083).
        api.MapGet("/analyses/{id:guid}/findings/{findingId:long}/neighbours", GetNeighboursAsync);

        api.MapGet("/analyses/{id:guid}/dependencies", ListDependenciesAsync);

        // The analysis's code coverage: totals, files and lines (ADR 0051).
        api.MapCoverageEndpoints();

        // The analysis's coupling and cohesion architecture metrics.
        api.MapArchitectureEndpoints();

        api.MapOverviewEndpoints();

        return routes;
    }

    private static async Task<List<ProjectSummary>> ListProjectsAsync(LydiusDbContext db, TimeProvider time, CancellationToken ct)
    {
        var defaultWindowDays = await ServerSettingsStore.ActiveBranchWindowDaysAsync(db, ct);
        var now = time.GetUtcNow();

        var rows = await db.Projects
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.RepoUrl,
                p.MainBranch,
                p.CreatedAt,
                p.ActiveBranchWindowDays,
                BranchCount = p.Branches.Count,
                LatestMain = db.Analyses
                    .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.IsMain)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Select(ToSummary)
                    .FirstOrDefault(),
                RecentMain = db.Analyses
                    .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.IsMain)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Take(ProjectTrendLength)
                    .Select(a => new ProjectTrendPoint(
                        a.Id,
                        a.CreatedAt,
                        a.GateStatus,
                        a.NewIssues + a.ExistingIssues - a.AdvisoryNewIssues - a.AdvisoryExistingIssues - a.HotspotNewIssues - a.HotspotExistingIssues - a.CodeSmellNewIssues - a.CodeSmellExistingIssues,
                        a.NewIssues - a.AdvisoryNewIssues - a.HotspotNewIssues - a.CodeSmellNewIssues,
                        a.FixedIssues,
                        a.AdvisoryNewIssues + a.AdvisoryExistingIssues,
                        a.HotspotNewIssues + a.HotspotExistingIssues,
                        a.CodeSmellNewIssues + a.CodeSmellExistingIssues))
                    .ToList(),
                BranchActivity = p.Branches.Select(b => new
                {
                    b.IsMain,
                    LatestAt = db.Analyses
                        .Where(a => a.BranchId == b.Id)
                        .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                        .Select(a => (DateTimeOffset?)a.CreatedAt)
                        .FirstOrDefault(),
                }).ToList(),
            })
            .ToListAsync(ct);

        var latestIds = rows.Where(p => p.LatestMain is not null).Select(p => p.LatestMain!.Id).ToList();
        var findingCounts = await db.Findings
            .AsNoTracking()
            .Where(f => latestIds.Contains(f.AnalysisId))
            .NotDismissed(db)
            .GroupBy(f => new { f.AnalysisId, f.Severity, f.Kind, f.IsSecurityHotspot, f.IsCodeSmell })
            .Select(g => new ProjectFindingCount(g.Key.AnalysisId, g.Key.Severity, g.Key.Kind, g.Key.IsSecurityHotspot, g.Key.IsCodeSmell, g.Count()))
            .ToListAsync(ct);
        var findingsByAnalysis = findingCounts.ToLookup(c => c.AnalysisId);

        var mergeRequestActivity = await db.Analyses
            .AsNoTracking()
            .Where(a => a.MergeRequestId != null)
            .GroupBy(a => new { a.Branch!.ProjectId, a.MergeRequestId })
            .Select(g => new { g.Key.ProjectId, LatestAt = g.Max(a => a.CreatedAt) })
            .ToListAsync(ct);
        var mrByProject = mergeRequestActivity.ToLookup(m => m.ProjectId);

        return [.. rows.Select(p =>
        {
            var windowDays = p.ActiveBranchWindowDays ?? defaultWindowDays;
            var activeCount = windowDays <= 0
                ? p.BranchCount
                : p.BranchActivity.Count(b => b.IsMain || (b.LatestAt is { } at && at >= now.AddDays(-windowDays)));
            var activeMrCount = windowDays <= 0
                ? mrByProject[p.Id].Count()
                : mrByProject[p.Id].Count(m => m.LatestAt >= now.AddDays(-windowDays));
            var (severities, advisorySeverities, hotspotSeverities, codeSmellSeverities, kinds) = SummarizeFindings(p.LatestMain?.Id, findingsByAnalysis);
            return new ProjectSummary(
                p.Id,
                p.Name,
                p.RepoUrl,
                p.MainBranch,
                p.CreatedAt,
                p.BranchCount,
                p.LatestMain,
                activeCount,
                severities,
                kinds,
                [.. p.RecentMain.AsEnumerable().Reverse()],
                activeMrCount,
                advisorySeverities,
                hotspotSeverities,
                codeSmellSeverities);
        })];
    }

    private static (
        IReadOnlyList<SeverityCount> Severities,
        IReadOnlyList<SeverityCount> AdvisorySeverities,
        IReadOnlyList<SeverityCount> HotspotSeverities,
        IReadOnlyList<SeverityCount> CodeSmellSeverities,
        IReadOnlyList<KindCount> Kinds)
        SummarizeFindings(Guid? analysisId, ILookup<Guid, ProjectFindingCount> byAnalysis)
    {
        if (analysisId is not { } id)
        {
            return ([], [], [], [], []);
        }

        var items = byAnalysis[id];
        return (
            SeveritiesOf(items.Where(c => c.Kind != FindingKind.Sca && !c.IsSecurityHotspot && !c.IsCodeSmell).Select(c => (c.Severity, c.Count))),
            SeveritiesOf(items.Where(c => c.Kind == FindingKind.Sca).Select(c => (c.Severity, c.Count))),
            SeveritiesOf(items.Where(c => c.Kind != FindingKind.Sca && c.IsSecurityHotspot).Select(c => (c.Severity, c.Count))),
            SeveritiesOf(items.Where(c => c.Kind != FindingKind.Sca && !c.IsSecurityHotspot && c.IsCodeSmell).Select(c => (c.Severity, c.Count))),
            [.. items.GroupBy(c => c.Kind).OrderBy(g => g.Key).Select(g => new KindCount(g.Key, g.Sum(c => c.Count)))]);
    }

    private sealed record ProjectFindingCount(Guid AnalysisId, Severity Severity, FindingKind Kind, bool IsSecurityHotspot, bool IsCodeSmell, int Count);

    private static IReadOnlyList<SeverityCount> SeveritiesOf(IEnumerable<(Severity Severity, int Count)> counts) =>
        [.. counts.GroupBy(c => c.Severity).OrderByDescending(g => g.Key).Select(g => new SeverityCount(g.Key, g.Sum(c => c.Count)))];

    private static async Task<IResult> GetProjectAsync(
        Guid id,
        string? branch,
        bool? includeAllBranches,
        LydiusDbContext db,
        IRuleRegistry rules,
        TimeProvider time,
        CancellationToken ct)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        if (project is null)
        {
            return Results.NotFound();
        }

        var serverSettings = await ServerSettingsStore.GetAsync(db, ct);
        var defaultWindowDays = serverSettings.ActiveBranchWindowDays;
        var effectiveWindowDays = project.ActiveBranchWindowDays ?? defaultWindowDays;
        var defaultQualityGate = serverSettings.QualityGate;
        var effectiveQualityGate = project.QualityGate ?? defaultQualityGate;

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

        var selected = (!string.IsNullOrEmpty(branch)
            ? ordered.FirstOrDefault(b => string.Equals(b.Name, branch, StringComparison.Ordinal))
            : null) ?? ordered.FirstOrDefault();
        if (selected?.LatestAnalysis is { } latestSummary)
        {
            var latestEntity = await db.Analyses.AsNoTracking().SingleAsync(a => a.Id == latestSummary.Id, ct);
            var breakdown = await BreakdownOfAsync(latestEntity, project.RuleStates, project.AnalysisExclusions, db, rules, ct);
            ordered[ordered.IndexOf(selected)] = selected with { LatestAnalysis = latestSummary with { Breakdown = breakdown } };
        }

        var totalBranchCount = ordered.Count;
        if (includeAllBranches != true && effectiveWindowDays > 0)
        {
            var cutoff = time.GetUtcNow().AddDays(-effectiveWindowDays);
            ordered =
            [
                .. ordered.Where(b =>
                    b.IsMain
                    || (b.LatestAnalysis is not null && b.LatestAnalysis.CreatedAt >= cutoff)
                    || (!string.IsNullOrEmpty(branch) && string.Equals(b.Name, branch, StringComparison.Ordinal))),
            ];
        }

        return Results.Ok(new ProjectDetail(
            project.Id,
            project.Name,
            project.RepoUrl,
            project.MainBranch,
            project.CreatedAt,
            ordered,
            project.RuleStates,
            project.RuleSettings,
            totalBranchCount,
            project.ActiveBranchWindowDays,
            effectiveWindowDays,
            defaultWindowDays,
            project.QualityGate,
            effectiveQualityGate,
            defaultQualityGate,
            project.SeverityOverrides,
            serverSettings.SeverityOverrides,
            project.AnalysisExclusions,
            project.CoverageExclusions,
            project.BranchRetentionRules,
            serverSettings.BranchRetentionRules,
            serverSettings.RuleStates));
    }

    private static async Task<IResult> ListMergeRequestsAsync(
        Guid id,
        bool? includeAll,
        LydiusDbContext db,
        TimeProvider time,
        CancellationToken ct)
    {
        var project = await db.Projects
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new { p.Id, p.ActiveBranchWindowDays })
            .SingleOrDefaultAsync(ct);
        if (project is null)
        {
            return Results.NotFound();
        }

        var defaultWindowDays = await ServerSettingsStore.ActiveBranchWindowDaysAsync(db, ct);
        var effectiveWindowDays = project.ActiveBranchWindowDays ?? defaultWindowDays;

        var runs = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Branch!.ProjectId == id && a.MergeRequestId != null)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Select(ToSummary)
            .ToListAsync(ct);

        var all = runs
            .GroupBy(a => a.MergeRequestId!, StringComparer.Ordinal)
            .Select(g =>
            {
                var latest = g.First();
                return new MergeRequestSummary(
                    g.Key,
                    latest.BranchName,
                    latest.TargetBranch ?? string.Empty,
                    g.Select(x => x.MergeRequestTitle).FirstOrDefault(t => t is not null),
                    g.Select(x => x.MergeRequestUrl).FirstOrDefault(u => u is not null),
                    g.Count(),
                    latest);
            })
            .OrderByDescending(mr => mr.LatestAnalysis.CreatedAt)
            .ThenByDescending(mr => mr.LatestAnalysis.Id)
            .ToList();

        var totalCount = all.Count;
        if (includeAll != true && effectiveWindowDays > 0)
        {
            var cutoff = time.GetUtcNow().AddDays(-effectiveWindowDays);
            all = [.. all.Where(mr => mr.LatestAnalysis.CreatedAt >= cutoff)];
        }

        return Results.Ok(new MergeRequestList(all, totalCount, effectiveWindowDays));
    }

    private static async Task<IResult> GetMergeRequestAsync(
        Guid id,
        string mergeRequestId,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        var runs = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Branch!.ProjectId == id && a.MergeRequestId == mergeRequestId)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Select(ToSummary)
            .ToListAsync(ct);
        if (runs.Count == 0)
        {
            return Results.NotFound();
        }

        var latest = runs[0];
        var latestScope = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == latest.Id)
            .Select(a => new
            {
                Analysis = a,
                a.Branch!.Project!.RuleStates,
                a.Branch.Project.AnalysisExclusions,
            })
            .SingleAsync(ct);
        latest = latest with
        {
            Breakdown = await BreakdownOfAsync(latestScope.Analysis, latestScope.RuleStates, latestScope.AnalysisExclusions, db, rules, ct),
        };
        return Results.Ok(new MergeRequestSummary(
            mergeRequestId,
            latest.BranchName,
            latest.TargetBranch ?? string.Empty,
            runs.Select(x => x.MergeRequestTitle).FirstOrDefault(t => t is not null),
            runs.Select(x => x.MergeRequestUrl).FirstOrDefault(u => u is not null),
            runs.Count,
            latest));
    }

    private static async Task<IResult> ListMergeRequestAnalysesAsync(
        Guid id,
        string mergeRequestId,
        int? page,
        int? pageSize,
        LydiusDbContext db,
        CancellationToken ct)
    {
        var query = db.Analyses
            .AsNoTracking()
            .Where(a => a.Branch!.ProjectId == id && a.MergeRequestId == mergeRequestId);
        var total = await query.CountAsync(ct);
        if (total == 0)
        {
            return Results.NotFound();
        }

        var (pageNumber, size) = Paging(page, pageSize);
        var items = await query
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Skip((pageNumber - 1) * size).Take(size)
            .Select(ToSummary)
            .ToListAsync(ct);
        return Results.Ok(new PagedResult<AnalysisSummary>(items, total, pageNumber, size));
    }

    private static async Task<IResult> ListBranchAnalysesAsync(Guid id, int? page, int? pageSize, LydiusDbContext db, CancellationToken ct)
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
    }

    private static async Task<IResult> GetAnalysisAsync(Guid id, LydiusDbContext db, IRuleRegistry rules, CancellationToken ct)
    {
        var detail = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                Analysis = a,
                BranchName = a.Branch!.Name,
                a.Branch.ProjectId,
                ProjectName = a.Branch.Project!.Name,
                a.Branch.Project.RuleStates,
                a.Branch.Project.AnalysisExclusions,
                Baseline = db.Analyses
                    .Where(b => b.Id == a.BaselineAnalysisId)
                    .Select(b => new { BranchName = b.Branch!.Name, b.CommitSha })
                    .FirstOrDefault(),
            })
            .SingleOrDefaultAsync(ct);

        if (detail is null)
        {
            return Results.NotFound();
        }

        var breakdown = await BreakdownOfAsync(detail.Analysis, detail.RuleStates, detail.AnalysisExclusions, db, rules, ct);
        return Results.Ok(new AnalysisDetail(
            SummaryOf(detail.Analysis, detail.BranchName) with { Breakdown = breakdown },
            detail.ProjectId, detail.ProjectName, detail.Baseline?.BranchName, detail.Baseline?.CommitSha));
    }

    private readonly record struct CategoryFlags(string Fingerprint, bool IsAdvisory, bool IsHotspot, bool IsCodeSmell);

    private readonly record struct CategoryTotals(int Code, int CodeSmells, int Hotspots, int Advisories);

    private static async Task<CategoryBreakdown> BreakdownOfAsync(
        Analysis a,
        RuleStates projectRuleStates,
        IReadOnlyList<string> analysisExclusions,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        var fixedTotals = await FixedByCategoryAsync(a, projectRuleStates, analysisExclusions, db, rules, ct);
        var dismissedTotals = await DismissedByCategoryAsync(a, db, ct);
        return new CategoryBreakdown(
            new CategoryCounts(fixedTotals.Code, dismissedTotals.Code),
            new CategoryCounts(fixedTotals.CodeSmells, dismissedTotals.CodeSmells),
            new CategoryCounts(fixedTotals.Hotspots, dismissedTotals.Hotspots),
            new CategoryCounts(fixedTotals.Advisories, dismissedTotals.Advisories));
    }

    private static async Task<CategoryTotals> FixedByCategoryAsync(
        Analysis a,
        RuleStates projectRuleStates,
        IReadOnlyList<string> analysisExclusions,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        if (a.FixedIssues == 0 || a.BaselineAnalysisId is not { } baselineId)
        {
            return default;
        }

        var serverStates = await ServerSettingsStore.RuleStatesAsync(db, ct);
        var scope = new AnalysisScope(RuleSelection.DisabledRules(rules, serverStates, projectRuleStates), analysisExclusions);
        var rows = await db.Findings
            .AsNoTracking()
            .Where(f => f.AnalysisId == baselineId && !db.Findings.Any(c => c.AnalysisId == a.Id && c.Fingerprint == f.Fingerprint))
            .Select(f => new { f.Fingerprint, f.Kind, f.RuleId, f.FilePath, f.IsSecurityHotspot, f.IsCodeSmell })
            .ToListAsync(ct);

        return CountByCategory(rows
            .Where(f => scope.Includes(f.Kind, f.RuleId, f.FilePath))
            .Select(f => new CategoryFlags(
                f.Fingerprint,
                f.Kind == FindingKind.Sca,
                f.Kind != FindingKind.Sca && f.IsSecurityHotspot,
                f.Kind != FindingKind.Sca && !f.IsSecurityHotspot && f.IsCodeSmell)));
    }

    private static async Task<CategoryTotals> DismissedByCategoryAsync(Analysis a, LydiusDbContext db, CancellationToken ct)
    {
        if (a.DismissedIssues == 0)
        {
            return default;
        }

        // The same findings the analysis's "dismissed only" list shows (ADR 0045), so a panel's figure matches it.
        var dismissedIssues = db.Issues.Where(i => i.BranchId == a.BranchId && Dismissed.Contains(i.Status));
        var rows = await DismissedFindings(db, a.Id, dismissedIssues, FindingScope.Analysis)
            .Select(f => new CategoryFlags(
                f.Fingerprint,
                f.Kind == FindingKind.Sca,
                f.Kind != FindingKind.Sca && f.IsSecurityHotspot,
                f.Kind != FindingKind.Sca && !f.IsSecurityHotspot && f.IsCodeSmell))
            .Distinct()
            .ToListAsync(ct);

        return CountByCategory(rows);
    }

    private static CategoryTotals CountByCategory(IEnumerable<CategoryFlags> rows)
    {
        int code = 0, codeSmells = 0, hotspots = 0, advisories = 0;
        foreach (var g in rows.GroupBy(r => r.Fingerprint, StringComparer.Ordinal))
        {
            if (g.Any(r => r.IsAdvisory))
            {
                advisories++;
            }
            else if (g.Any(r => r.IsHotspot))
            {
                hotspots++;
            }
            else if (g.Any(r => r.IsCodeSmell))
            {
                codeSmells++;
            }
            else
            {
                code++;
            }
        }

        return new CategoryTotals(code, codeSmells, hotspots, advisories);
    }

    /// <summary>A findings list before paging: what it lists, and the findings its facets count.</summary>
    private sealed record FindingList(
        IQueryable<FindingRecord> Query, IQueryable<FindingRecord> Counted, IQueryable<FindingRecord> Dismissed, Guid BranchId);

    /// <summary>The findings of an analysis that <paramref name="filter"/> lists; null when there is no such analysis.</summary>
    private static async Task<FindingList?> FindingListAsync(Guid id, FindingFilter filter, LydiusDbContext db, CancellationToken ct)
    {
        var analysis = await db.Analyses.Where(a => a.Id == id).Select(a => new { a.BranchId, a.GateFailures }).SingleOrDefaultAsync(ct);
        if (analysis is null)
        {
            return null;
        }

        var branchId = analysis.BranchId;

        // The analysis's findings that count, and the dismissed findings it lists (ADR 0045).
        var dismissedIssues = db.Issues.Where(i => i.BranchId == branchId && Dismissed.Contains(i.Status));
        var counted = db.Findings.AsNoTracking()
            .Where(f => f.AnalysisId == id && !dismissedIssues.Any(i => i.Fingerprint == f.Fingerprint));
        var dismissed = DismissedFindings(db, id, dismissedIssues, filter.Scope ?? FindingScope.Analysis);

        // Code issues, code smells, security hotspots and dependency advisories are listed apart (ADR 0057).
        counted = counted.Matching(new FindingCriteria(Kinds: filter.Kind, Hotspot: filter.Hotspot, CodeSmell: filter.CodeSmell));
        dismissed = dismissed.Matching(new FindingCriteria(Kinds: filter.Kind, Hotspot: filter.Hotspot, CodeSmell: filter.CodeSmell));

        // Blocking issues (ADR 0070): those the failed gate conditions counted. They are a list of their own, so its
        // facets count only them; dismissed ones never count.
        if (filter.Blocking == true)
        {
            counted = Blocking(counted, id, analysis.GateFailures);
            dismissed = dismissed.Where(_ => false);
        }

        var listed = filter.Dismissed switch
        {
            true => dismissed,
            false => counted,
            null => counted.Concat(dismissed),
        };

        // A finding of an earlier analysis is not new on the branch now.
        var query = listed
            .Matching(new FindingCriteria(filter.Severity, RuleId: filter.RuleId, NewOnly: filter.NewOnly == true, Search: filter.Q))
            .Where(f => filter.NewOnly != true || f.AnalysisId == id)
            // "Existing" is what the panels count besides the new ones: everything that was in the baseline.
            .Where(f => filter.ExistingOnly != true || !f.IsNew);
        return new FindingList(query, counted, dismissed, branchId);
    }

    private static IResult UnknownGroupBy() =>
        Results.BadRequest($"groupBy must be auto or one of {string.Join(", ", FindingGrouping.Kinds)}.");

    /// <summary>
    /// Where a finding is in a list of its analysis, and the findings before and after it, in the order the list shows
    /// them: group by group when it is grouped (ADR 0083). All empty when the list does not have the finding.
    /// </summary>
    private static async Task<IResult> GetNeighboursAsync(
        Guid id,
        long findingId,
        [AsParameters] FindingFilter filter,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        if (await FindingListAsync(id, filter, db, ct) is not { } list)
        {
            return Results.NotFound();
        }

        var groupedBy = await FindingGrouping.ChooseAsync(list.Query, filter.GroupBy, false, ct);
        if (groupedBy is null)
        {
            return UnknownGroupBy();
        }

        var rows = await list.Query
            .Sorted(filter.Sort)
            .Select(f => new FindingGrouping.Place(f.Id, f.AnalysisId, f.RuleId, f.Kind, f.FilePath, f.Severity))
            .ToListAsync(ct);
        if (groupedBy != FindingGrouping.None)
        {
            var groups = await FindingGrouping.SummariesAsync(list.Query, id, groupedBy, rules, ct);
            rows = FindingGrouping.InGroupOrder(rows, groups, groupedBy, rules);
        }

        var index = rows.FindIndex(r => r.Id == findingId);
        FindingNeighbour? At(int i) => index >= 0 && i >= 0 && i < rows.Count ? new(rows[i].Id, rows[i].AnalysisId) : null;
        return Results.Ok(new FindingNeighbours(index < 0 ? null : index + 1, rows.Count, At(index - 1), At(index + 1)));
    }

    private static async Task<IResult> ListFindingsAsync(
        Guid id,
        [AsParameters] FindingFilter filter,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        if (await FindingListAsync(id, filter, db, ct) is not { } list)
        {
            return Results.NotFound();
        }

        var (query, counted, dismissed, branchId) = list;
        var (pageNumber, size) = Paging(filter.Page, filter.PageSize);

        // Grouped lists (ADR 0058): the groups over the whole result, then the findings of the group that is opened.
        // `auto` leaves short lists flat and groups long ones by rule group.
        var groupedBy = await FindingGrouping.ChooseAsync(query, filter.GroupBy, filter.Group is not null, ct);
        if (groupedBy is null)
        {
            return UnknownGroupBy();
        }

        if (groupedBy != FindingGrouping.None)
        {
            if (filter.Group is { } group)
            {
                query = await FindingGrouping.InGroupAsync(query, groupedBy, group, rules, ct);
            }
            else
            {
                var groups = await FindingGrouping.SummariesAsync(query, id, groupedBy, rules, ct);
                return Results.Ok(new FindingsPage(
                    [], groups.Sum(g => g.Count), 1, size, await FacetsAsync(counted, dismissed, rules, ct), groups, groupedBy));
            }
        }

        var rows = await query
            .Sorted(filter.Sort)
            .Skip((pageNumber - 1) * size).Take(size)
            .Select(f => new
            {
                Item = new FindingItem(
                    f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.Message, f.HelpUri,
                    f.IsNew && f.AnalysisId == id, null, f.AnalysisId == id ? null : f.AnalysisId,
                    null, null, f.IsSecurityHotspot, f.IsCodeSmell),
                RecordIsNew = f.IsNew,
                Dismissal = db.Issues
                    .Where(i => i.BranchId == branchId && i.Fingerprint == f.Fingerprint)
                    .Select(i => new DismissalRow(i.Status, i.DismissalComment, i.DismissedBy, i.DismissedAt))
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);
        var page = rows.Select(r => (Item: r.Item with
        {
            HelpUri = r.Item.HelpUri ?? rules.DefaultHelpUri(r.Item.Kind, r.Item.RuleId),
            Dismissal = r.Dismissal?.ToContract(),
            RuleGroup = RuleGroups.Of(rules, r.Item.Kind, r.Item.RuleId),
        }, r.RecordIsNew)).ToList();

        // One issue in several places shows once, with its places under it (ADR 0072).
        var items = await FindingRepeats.MarkAsync(query, page, FindingQueries.RepeatKeyFor(filter.Sort), id, ct);

        var facets = await FacetsAsync(counted, dismissed, rules, ct);
        return Results.Ok(new FindingsPage(items, await query.CountAsync(ct), pageNumber, size, facets, null, groupedBy));
    }

    /// <summary>
    /// The dismissed findings an analysis's list shows (ADR 0045): for the analysis, those dismissed from its own
    /// findings (and older dismissals that recorded no analysis); for its branch, every dismissed issue of the branch,
    /// at the last analysis that reported it, even if this one no longer does.
    /// </summary>
    private static IQueryable<FindingRecord> DismissedFindings(
        LydiusDbContext db, Guid analysisId, IQueryable<Issue> dismissedIssues, FindingScope scope) =>
        scope == FindingScope.Branch
            ? db.Findings.AsNoTracking()
                .Where(f => dismissedIssues.Any(i => i.Fingerprint == f.Fingerprint && i.LastSeenAnalysisId == f.AnalysisId))
            : db.Findings.AsNoTracking()
                .Where(f => f.AnalysisId == analysisId && dismissedIssues.Any(i => i.Fingerprint == f.Fingerprint
                    && (i.DismissedInAnalysisId == analysisId || i.DismissedInAnalysisId == null)));

    /// <summary>
    /// Dismissed findings do not count (ADR 0033): the severity, rule and new counts leave them out; the total and the
    /// dismissed count include the dismissed findings the list shows.
    /// </summary>
    private static async Task<FindingFacets> FacetsAsync(
        IQueryable<FindingRecord> counted, IQueryable<FindingRecord> dismissed, IRuleRegistry rules, CancellationToken ct)
    {
        var severityCounts = await counted.GroupBy(f => f.Severity).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var ruleCounts = (await counted.GroupBy(f => f.RuleId).Select(g => new { g.Key, Kind = g.Min(f => f.Kind), Count = g.Count() }).ToListAsync(ct))
            .Select(g => new RuleCount(g.Key, g.Count, RuleGroups.Of(rules, g.Kind, g.Key)))
            .ToList();
        var dismissedCount = await dismissed.CountAsync(ct);
        return new FindingFacets(
            [.. severityCounts.OrderByDescending(s => s.Key).Select(s => new SeverityCount(s.Key, s.Count))],
            [.. ruleCounts.OrderByDescending(r => r.Count).ThenBy(r => r.RuleId, StringComparer.Ordinal)],
            await counted.CountAsync(f => f.IsNew, ct),
            severityCounts.Sum(s => s.Count) + dismissedCount,
            dismissedCount);
    }

    private static async Task<IResult> ListFixedAsync(
        Guid id,
        [AsParameters] FixedFilter filter,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        var analysis = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new { a.BaselineAnalysisId, a.Branch!.Project!.RuleStates, a.Branch.Project.AnalysisExclusions })
            .SingleOrDefaultAsync(ct);
        if (analysis is null)
        {
            return Results.NotFound();
        }

        var (pageNumber, size) = Paging(filter.Page, filter.PageSize);
        if (analysis.BaselineAnalysisId is not { } baselineId)
        {
            return Results.Ok(new PagedResult<FindingItem>([], 0, pageNumber, size));
        }

        var serverStates = await ServerSettingsStore.RuleStatesAsync(db, ct);
        var scope = new AnalysisScope(RuleSelection.DisabledRules(rules, serverStates, analysis.RuleStates), analysis.AnalysisExclusions);
        var fixedFindings = (await db.Findings
                .AsNoTracking()
                .Where(f => f.AnalysisId == baselineId && !db.Findings.Any(c => c.AnalysisId == id && c.Fingerprint == f.Fingerprint))
                .Matching(new FindingCriteria(Kinds: filter.Kind, Hotspot: filter.Hotspot, CodeSmell: filter.CodeSmell))
                .Select(f => new FindingItem(f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.Message, f.HelpUri, false))
                .ToListAsync(ct))
            .Where(f => scope.Includes(f.Kind, f.RuleId, f.FilePath))
            .Select(f => f with { HelpUri = f.HelpUri ?? rules.DefaultHelpUri(f.Kind, f.RuleId) })
            .OrderByDescending(f => f.Severity)
            .ThenBy(f => f.FilePath, StringComparer.Ordinal)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)
            .ThenBy(f => f.Id)
            .ToList();

        return Results.Ok(new PagedResult<FindingItem>(
            [.. fixedFindings.Skip((pageNumber - 1) * size).Take(size)], fixedFindings.Count, pageNumber, size));
    }

    private static async Task<IResult> GetFixedAsync(Guid id, long findingId, LydiusDbContext db, IRuleRegistry rules, CancellationToken ct)
    {
        var detail = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id && a.BaselineAnalysisId != null)
            .SelectMany(a => db.Findings.Where(f => f.Id == findingId && f.AnalysisId == a.BaselineAnalysisId), (a, f) => new
            {
                Item = new FindingItem(f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.Message, f.HelpUri, false, null, null, null, null, f.IsSecurityHotspot, f.IsCodeSmell),
                f.EndLine,
                f.SnippetStartLine,
                Before = f.SnippetBlob != null ? f.SnippetBlob.Content : null,
                StillReported = db.Findings.Any(c => c.AnalysisId == a.Id && c.Fingerprint == f.Fingerprint),
                Analysis = a,
                BranchName = a.Branch!.Name,
                BaselineId = a.BaselineAnalysisId!.Value,
                a.Branch.ProjectId,
                ProjectName = a.Branch.Project!.Name,
            })
            .SingleOrDefaultAsync(ct);

        if (detail is null || detail.StillReported)
        {
            return Results.NotFound();
        }

        var fix = await db.FixSnippets
            .AsNoTracking()
            .Where(x => x.AnalysisId == id && x.FindingId == findingId)
            .Select(x => new { x.SnippetStartLine, After = x.SnippetBlob != null ? x.SnippetBlob.Content : null, x.FileRemoved })
            .SingleOrDefaultAsync(ct);

        return Results.Ok(new FixedFindingDetail(
            detail.Item with { HelpUri = detail.Item.HelpUri ?? rules.DefaultHelpUri(detail.Item.Kind, detail.Item.RuleId) },
            detail.EndLine,
            detail is { Before: { } before, SnippetStartLine: { } start } ? new CodeSnippet(start, before) : null,
            fix is { After: { } after, SnippetStartLine: { } afterStart } ? new CodeSnippet(afterStart, after) : null,
            fix is not null,
            fix?.FileRemoved ?? false,
            SummaryOf(detail.Analysis, detail.BranchName),
            detail.BaselineId,
            detail.ProjectId,
            detail.ProjectName));
    }

    private static async Task<IResult> GetFindingAsync(Guid id, long findingId, LydiusDbContext db, IRuleRegistry rules, CancellationToken ct)
    {
        var detail = await db.Findings
            .AsNoTracking()
            .Where(f => f.Id == findingId && f.AnalysisId == id)
            .Select(f => new
            {
                Item = new FindingItem(f.Id, f.Fingerprint, f.RuleId, f.Kind, f.Severity, f.FilePath, f.Line, f.Message, f.HelpUri, f.IsNew, null, null, null, null, f.IsSecurityHotspot, f.IsCodeSmell),
                f.EndLine,
                f.SnippetStartLine,
                Snippet = f.SnippetBlob != null ? f.SnippetBlob.Content : null,
                DependencyPaths = f.DependencyPathsBlob != null ? f.DependencyPathsBlob.Content : null,
                Complexity = f.ComplexityBlob != null ? f.ComplexityBlob.Content : null,
                Dismissal = db.Issues
                    .Where(i => i.BranchId == db.Analyses.Where(a => a.Id == f.AnalysisId).Select(a => a.BranchId).Single()
                        && i.Fingerprint == f.Fingerprint)
                    .Select(i => new DismissalRow(i.Status, i.DismissalComment, i.DismissedBy, i.DismissedAt))
                    .FirstOrDefault(),
                Analysis = db.Analyses
                    .Where(a => a.Id == f.AnalysisId)
                    .Select(a => new
                    {
                        Analysis = a,
                        BranchName = a.Branch!.Name,
                        a.Branch.ProjectId,
                        ProjectName = a.Branch.Project!.Name,
                    })
                    .Single(),
            })
            .SingleOrDefaultAsync(ct);

        if (detail is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new FindingDetail(
            detail.Item with
            {
                HelpUri = detail.Item.HelpUri ?? rules.DefaultHelpUri(detail.Item.Kind, detail.Item.RuleId),
                Dismissal = detail.Dismissal?.ToContract(),
            },
            detail.EndLine,
            detail is { Snippet: { } text, SnippetStartLine: { } start } ? new CodeSnippet(start, text) : null,
            DependencyPathsJson.Deserialize(detail.DependencyPaths),
            SummaryOf(detail.Analysis.Analysis, detail.Analysis.BranchName),
            detail.Analysis.ProjectId,
            detail.Analysis.ProjectName,
            ComplexityJson.Deserialize(detail.Complexity)));
    }

    private static async Task<IResult> ListDependenciesAsync(
        Guid id,
        LydiusDbContext db,
        PackageMetadataService metadataService,
        PackageMetadataQueue metadataQueue,
        CancellationToken ct)
    {
        var analysis = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                a.Id,
                DependenciesJson = a.DependencySnapshot != null ? a.DependencySnapshot.DependenciesJson : null,
            })
            .SingleOrDefaultAsync(ct);
        if (analysis is null)
        {
            return Results.NotFound();
        }

        // Sorted here, not by the database, so the order does not depend on its collation.
        // Assign deterministic 1-based IDs per response for DependsOn tree links.
        var dependencies = DependencySnapshotJson.Deserialize(analysis.DependenciesJson)
            .OrderBy(d => d.ManifestPath, StringComparer.Ordinal)
            .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.Name, StringComparer.Ordinal)
            .ThenBy(d => d.Version, StringComparer.Ordinal)
            .ThenBy(d => d.Ecosystem)
            .Select((d, index) => (Id: (long)(index + 1), Dependency: d))
            .ToList();
        var scaFindings = await db.Findings
            .AsNoTracking()
            .Where(f => f.AnalysisId == id && f.Kind == FindingKind.Sca)
            .Select(f => new { f.Id, f.RuleId, f.Severity, f.FilePath, f.Message })
            .ToListAsync(ct);

        // Advisories by (lockfile, package, version), read back from the SCA findings' messages.
        var advisories = scaFindings
            .SelectMany(f => ScaFindingMessage.AffectedPackages(f.Message)
                .Select(p => (Key: (f.FilePath, DependencySnapshot.Key(p.Name, p.Version!)), Advisory: new DependencyAdvisory(f.RuleId, f.Severity, f.Id))))
            .ToLookup(x => x.Key, x => x.Advisory, ManifestKeyComparer.Instance);

        var metadata = await metadataService.GetCachedAsync(
            dependencies.Select(x => (x.Dependency.Ecosystem, x.Dependency.Name, x.Dependency.Version)),
            ct);
        if (metadataQueue.IsEnabled && metadata.Missing.Count > 0)
        {
            metadataQueue.EnqueueRange(metadata.Missing);
        }

        var items = DependencyItems(dependencies, advisories, metadata.Descriptions);

        return Results.Ok(new DependencyList(
            items,
            dependencies.Any(x => x.Dependency.DependsOn is { Count: > 0 }),
            PendingMetadata: metadataQueue.IsEnabled && metadata.Missing.Count > 0));
    }

    /// <summary>The response items, each with its advisories, description and the ids of the packages it depends on in its lockfile.</summary>
    private static List<DependencyItem> DependencyItems(
        List<(long Id, SnapshotDependency Dependency)> dependencies,
        ILookup<(string FilePath, string Key), DependencyAdvisory> advisories,
        IReadOnlyDictionary<PackageKey, string?> descriptions)
    {
        var items = new List<DependencyItem>(dependencies.Count);
        foreach (var lockfile in dependencies.GroupBy(x => x.Dependency.ManifestPath, StringComparer.Ordinal))
        {
            // NuGet ids are case-insensitive; npm names are lowercase. Duplicate keys keep the first.
            var ids = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in lockfile)
            {
                ids.TryAdd(DependencySnapshot.Key(x.Dependency.Name, x.Dependency.Version), x.Id);
            }

            items.AddRange(lockfile.Select(x =>
            {
                var d = x.Dependency;
                var description = PackageKey.TryNormalize(d.Ecosystem, d.Name, d.Version) is { } key
                    && descriptions.TryGetValue(key, out var desc)
                    ? desc
                    : null;
                return new DependencyItem(
                    x.Id,
                    d.Ecosystem,
                    d.Name,
                    d.Version,
                    d.IsDirect,
                    d.ManifestPath,
                    [.. (d.DependsOn ?? []).Select(k => ids.TryGetValue(k, out var childId) ? childId : (long?)null).OfType<long>().Distinct()],
                    [.. advisories[(d.ManifestPath, DependencySnapshot.Key(d.Name, d.Version))]
                        .DistinctBy(a => a.Id)
                        .OrderByDescending(a => a.Severity).ThenBy(a => a.Id, StringComparer.Ordinal)],
                    description);
            }));
        }

        return items;
    }

    /// <summary>
    /// The findings of <paramref name="analysisId"/> that its failed gate conditions counted: what blocks the gate
    /// (ADR 0070). None when it passed.
    /// </summary>
    private static IQueryable<FindingRecord> Blocking(
        IQueryable<FindingRecord> counted, Guid analysisId, IReadOnlyList<GateFailure> failures)
    {
        IQueryable<FindingRecord>? blocking = null;
        foreach (var failure in failures)
        {
            var severities = failure.Severities.ToArray();
            var matching = counted.Where(f => severities.Contains(f.Severity));
            if (failure.Scope == QualityGateScope.New)
            {
                matching = matching.Where(f => f.IsNew && f.AnalysisId == analysisId);
            }

            matching = failure.Category switch
            {
                QualityGateCategory.Code => matching.Where(f => f.Kind != FindingKind.Sca && !f.IsSecurityHotspot && !f.IsCodeSmell),
                QualityGateCategory.Advisories => matching.Where(f => f.Kind == FindingKind.Sca),
                QualityGateCategory.Hotspots => matching.Where(f => f.Kind != FindingKind.Sca && f.IsSecurityHotspot),
                QualityGateCategory.CodeSmells => matching.Where(f => f.Kind != FindingKind.Sca && !f.IsSecurityHotspot && f.IsCodeSmell),
                _ => matching,
            };
            blocking = blocking is null ? matching : blocking.Union(matching);
        }

        return blocking ?? counted.Where(_ => false);
    }

    private static (int Page, int PageSize) Paging(int? page, int? pageSize) =>
        FindingQueries.Paging(page, pageSize, DefaultPageSize, MaxPageSize);
}

/// <summary>Query string of <c>GET /api/analyses/{id}/findings</c>: <c>?q=sql&amp;sort=location&amp;severity=High&amp;severity=Critical&amp;ruleId=X&amp;newOnly=true&amp;dismissed=false&amp;scope=Branch&amp;page=2</c>.</summary>
/// <param name="Dismissed">True for dismissed findings only, false to leave them out, null for all.</param>
/// <param name="Scope">Which dismissed findings are listed; <see cref="FindingScope.Analysis"/> when missing.</param>
/// <param name="Kind">Only these kinds: <c>Sca</c> for the dependency advisories, <c>Sast</c> and <c>Secret</c> for code issues, security hotspots and code smells (ADR 0057).</param>
/// <param name="Blocking">True for the blocking issues only: those the quality gate conditions the analysis failed counted (ADR 0070).</param>
/// <param name="Hotspot">True for security hotspots only, false for non-hotspots only, null for both.</param>
/// <param name="CodeSmell">True for code smells only, false for non-code-smells only, null for both.</param>
/// <param name="ExistingOnly">True for the findings that are not new: those the baseline already had.</param>
internal sealed record FindingFilter(Severity[]? Severity, string? RuleId, bool? NewOnly, bool? Dismissed, FindingScope? Scope, int? Page, int? PageSize, FindingKind[]? Kind = null, string? Q = null, string? Sort = null, string? GroupBy = null, string? Group = null, bool? Blocking = null, bool? Hotspot = null, bool? CodeSmell = null, bool? ExistingOnly = null);

/// <summary>The query of the fixed list: paging, and the category whose panel was followed.</summary>
internal sealed record FixedFilter(int? Page, int? PageSize, FindingKind[]? Kind = null, bool? Hotspot = null, bool? CodeSmell = null);

/// <summary>Which dismissed findings an analysis's finding list shows (ADR 0045).</summary>
internal enum FindingScope
{
    /// <summary>Those dismissed from this analysis's own findings: the analysis page.</summary>
    Analysis,

    /// <summary>Every dismissed issue of the analysis's branch, also those it no longer reports: the project's issues tab.</summary>
    Branch,
}

/// <summary>(lockfile path, <c>name@version</c>), the package part compared ignoring case.</summary>
internal sealed class ManifestKeyComparer : IEqualityComparer<(string ManifestPath, string Package)>
{
    public static readonly ManifestKeyComparer Instance = new();

    public bool Equals((string ManifestPath, string Package) x, (string ManifestPath, string Package) y) =>
        StringComparer.Ordinal.Equals(x.ManifestPath, y.ManifestPath) && StringComparer.OrdinalIgnoreCase.Equals(x.Package, y.Package);

    public int GetHashCode((string ManifestPath, string Package) obj) =>
        HashCode.Combine(StringComparer.Ordinal.GetHashCode(obj.ManifestPath), StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Package));
}
