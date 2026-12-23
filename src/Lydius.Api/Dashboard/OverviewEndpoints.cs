using Lydius.Api.Issues;
using Lydius.Core.Findings;
using Lydius.Core.Contracts;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>The dashboard's home page and charts: status across projects, and a branch's issues over time (ADR 0028).</summary>
internal static class OverviewEndpoints
{
    public const int DefaultDays = 30;
    public const int MaxDays = 90;
    public const int RecentAnalysisCount = 8;
    public const int VulnerabilityFeedPageSize = 10;
    public const int DefaultTrendLimit = 30;
    public const int MaxTrendLimit = 100;

    public static RouteGroupBuilder MapOverviewEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/overview", GetOverviewAsync);

        // The newest advisories, a page at a time: all synced ones, or only those open on a project's main branch.
        api.MapGet("/vulnerabilities", GetVulnerabilityFeedAsync);

        // A branch's latest analyses, oldest first, with their findings per severity: the project page's chart.
        api.MapGet("/branches/{id:guid}/trend", async (Guid id, int? limit, LydiusDbContext db, CancellationToken ct) =>
        {
            if (!await db.Branches.AnyAsync(b => b.Id == id, ct))
            {
                return Results.NotFound();
            }

            return Results.Ok(await BuildTrendAsync(db, db.Analyses.AsNoTracking().Where(a => a.BranchId == id), limit, ct));
        });

        // A merge request's latest analyses, oldest first, with their findings per severity.
        api.MapGet("/projects/{id:guid}/merge-requests/{mergeRequestId}/trend", async (
            Guid id,
            string mergeRequestId,
            int? limit,
            LydiusDbContext db,
            CancellationToken ct) =>
        {
            var query = db.Analyses
                .AsNoTracking()
                .Where(a => a.Branch!.ProjectId == id && a.MergeRequestId == mergeRequestId);
            if (!await query.AnyAsync(ct))
            {
                return Results.NotFound();
            }

            return Results.Ok(await BuildTrendAsync(db, query, limit, ct));
        });

        return api;
    }

    private static async Task<List<TrendPoint>> BuildTrendAsync(
        LydiusDbContext db,
        IQueryable<Data.Entities.Analysis> source,
        int? limit,
        CancellationToken ct)
    {
        var take = Math.Clamp(limit ?? DefaultTrendLimit, 1, MaxTrendLimit);
        var analyses = await source
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Take(take)
            .Select(DashboardEndpoints.ToSummary)
            .ToListAsync(ct);
        var ids = analyses.Select(a => a.Id).ToList();
        var counts = (await db.Findings
                .AsNoTracking()
                .Where(f => ids.Contains(f.AnalysisId))
                .NotDismissed(db)
                .GroupBy(f => new { f.AnalysisId, f.Severity, IsAdvisory = f.Kind == FindingKind.Sca, IsHotspot = f.Kind != FindingKind.Sca && f.IsSecurityHotspot, IsCodeSmell = f.Kind != FindingKind.Sca && !f.IsSecurityHotspot && f.IsCodeSmell })
                .Select(g => new { g.Key.AnalysisId, g.Key.Severity, g.Key.IsAdvisory, g.Key.IsHotspot, g.Key.IsCodeSmell, Count = g.Count() })
                .ToListAsync(ct))
            .ToLookup(c => c.AnalysisId);

        analyses.Reverse();
        return analyses
            .Select(a => new TrendPoint(
                a,
                SeverityCounts(counts[a.Id].Where(c => !c.IsAdvisory && !c.IsHotspot && !c.IsCodeSmell).Select(c => (c.Severity, c.Count))),
                SeverityCounts(counts[a.Id].Where(c => c.IsAdvisory).Select(c => (c.Severity, c.Count))),
                SeverityCounts(counts[a.Id].Where(c => c.IsHotspot).Select(c => (c.Severity, c.Count))),
                SeverityCounts(counts[a.Id].Where(c => c.IsCodeSmell).Select(c => (c.Severity, c.Count)))))
            .ToList();
    }

    private static DateOnly Day(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);

    /// <summary>Counts per severity, most severe first, leaving out severities with none.</summary>
    private static IReadOnlyList<SeverityCount> SeverityCounts(IEnumerable<(Severity Severity, int Count)> counts) =>
        [.. counts
            .GroupBy(c => c.Severity)
            .OrderByDescending(g => g.Key)
            .Select(g => new SeverityCount(g.Key, g.Sum(c => c.Count)))];

    /// <summary>
    /// A page of the feed, newest published first (unknown dates last), then most severe. Each advisory lists the projects whose
    /// latest main-branch analysis has it open (dismissed findings do not count, ADR 0033). Withdrawn advisories never show.
    /// </summary>
    private static async Task<IResult> GetVulnerabilityFeedAsync(
        string? scope,
        int? page,
        LydiusDbContext db,
        CancellationToken ct)
    {
        var feedScope = scope switch
        {
            null => FeedScope.All,
            _ when string.Equals(scope, "all", StringComparison.OrdinalIgnoreCase) => FeedScope.All,
            _ when string.Equals(scope, "projects", StringComparison.OrdinalIgnoreCase) => FeedScope.Projects,
            _ => (FeedScope?)null,
        };
        if (feedScope is null)
        {
            return Results.BadRequest();
        }

        var latestMain = await db.Projects
            .AsNoTracking()
            .Select(p => new
            {
                p.Id,
                p.Name,
                AnalysisId = db.Analyses
                    .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.IsMain)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Select(a => (Guid?)a.Id)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);
        var projectOfAnalysis = latestMain
            .Where(p => p.AnalysisId is not null)
            .ToDictionary(p => p.AnalysisId!.Value, p => (p.Id, p.Name));
        var analysisIds = projectOfAnalysis.Keys.ToList();
        var openFindings = db.Findings
            .AsNoTracking()
            .Where(f => analysisIds.Contains(f.AnalysisId) && f.Kind == FindingKind.Sca)
            .NotDismissed(db);

        var advisories = db.Advisories.AsNoTracking().Where(a => a.Withdrawn == null);
        if (feedScope == FeedScope.Projects)
        {
            var openIds = await openFindings.Select(f => f.RuleId).Distinct().ToListAsync(ct);
            advisories = advisories.Where(a => openIds.Contains(a.Id));
        }

        var (pageNumber, size) = FindingQueries.Paging(page, null, VulnerabilityFeedPageSize, VulnerabilityFeedPageSize);
        var total = await advisories.CountAsync(ct);
        var rows = await advisories
            .OrderBy(a => a.Published == null).ThenByDescending(a => a.Published).ThenByDescending(a => a.Severity).ThenBy(a => a.Id)
            .Skip((pageNumber - 1) * size).Take(size)
            .Select(a => new { a.Id, a.Summary, a.Severity, a.Published })
            .ToListAsync(ct);
        var pageIds = rows.Select(a => a.Id).ToList();
        var affected = (await openFindings
                .Where(f => pageIds.Contains(f.RuleId))
                .OrderBy(f => f.Id)
                .Select(f => new { f.Id, f.AnalysisId, f.RuleId, f.Message, f.IsNew })
                .ToListAsync(ct))
            .ToLookup(f => f.RuleId);

        IReadOnlyList<VulnerabilityFeedItem> items = [.. rows.Select(a => new VulnerabilityFeedItem(
            a.Id,
            a.Summary,
            a.Severity,
            a.Published,
            [.. affected[a.Id]
                .Select(f => new AffectedProject(
                    projectOfAnalysis[f.AnalysisId].Id,
                    projectOfAnalysis[f.AnalysisId].Name,
                    f.AnalysisId,
                    f.Id,
                    f.Message,
                    f.IsNew))
                .OrderBy(p => p.ProjectName, StringComparer.OrdinalIgnoreCase)],
            Core.Rules.RuleCatalog.AdvisoryHelpUri(a.Id)))];
        return Results.Ok(new PagedResult<VulnerabilityFeedItem>(items, total, pageNumber, size));
    }

    private static async Task<Overview> GetOverviewAsync(int? days, LydiusDbContext db, TimeProvider time, CancellationToken ct)
    {
        var dayCount = Math.Clamp(days ?? DefaultDays, 7, MaxDays);
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var firstDay = today.AddDays(1 - dayCount);
        var windowStart = new DateTimeOffset(firstDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        var projects = await db.Projects
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                Latest = db.Analyses
                    .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.IsMain)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Select(DashboardEndpoints.ToSummary)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        // Findings of each project's latest main-branch analysis: what is open now. Dismissed ones do not count (ADR 0033).
        var latestIds = projects.Where(p => p.Latest is not null).Select(p => p.Latest!.Id).ToList();
        var counts = await db.Findings
            .AsNoTracking()
            .Where(f => latestIds.Contains(f.AnalysisId))
            .NotDismissed(db)
            .GroupBy(f => new { f.AnalysisId, f.Severity, f.Kind, f.IsSecurityHotspot, f.IsCodeSmell })
            .Select(g => new { g.Key.AnalysisId, g.Key.Severity, g.Key.Kind, g.Key.IsSecurityHotspot, g.Key.IsCodeSmell, Count = g.Count() })
            .ToListAsync(ct);
        var byAnalysis = counts.ToLookup(c => c.AnalysisId);

        var health = projects
            .Select(p => new ProjectHealth(
                p.Id,
                p.Name,
                p.Latest,
                p.Latest is null ? [] : SeverityCounts(byAnalysis[p.Latest.Id].Where(c => c.Kind != FindingKind.Sca && !c.IsSecurityHotspot && !c.IsCodeSmell).Select(c => (c.Severity, c.Count))),
                p.Latest is null ? [] : SeverityCounts(byAnalysis[p.Latest.Id].Where(c => c.Kind == FindingKind.Sca).Select(c => (c.Severity, c.Count))),
                p.Latest is null ? [] : SeverityCounts(byAnalysis[p.Latest.Id].Where(c => c.Kind != FindingKind.Sca && c.IsSecurityHotspot).Select(c => (c.Severity, c.Count))),
                p.Latest is null ? [] : SeverityCounts(byAnalysis[p.Latest.Id].Where(c => c.Kind != FindingKind.Sca && !c.IsSecurityHotspot && c.IsCodeSmell).Select(c => (c.Severity, c.Count)))))
            .ToList();

        var trend = await BuildOverviewTrendAsync(db, firstDay, today, dayCount, windowStart, ct);

        var recent = await db.Analyses
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Take(RecentAnalysisCount)
            .Select(a => new
            {
                Analysis = a,
                BranchName = a.Branch!.Name,
                a.Branch.ProjectId,
                ProjectName = a.Branch.Project!.Name,
            })
            .ToListAsync(ct);

        return new Overview(
            dayCount,
            health,
            SeverityCounts(counts.Where(c => c.Kind != FindingKind.Sca && !c.IsSecurityHotspot && !c.IsCodeSmell).Select(c => (c.Severity, c.Count))),
            [.. counts.GroupBy(c => c.Kind).OrderBy(g => g.Key).Select(g => new KindCount(g.Key, g.Sum(c => c.Count)))],
            trend,
            [.. recent.Select(r => new RecentAnalysis(DashboardEndpoints.SummaryOf(r.Analysis, r.BranchName), r.ProjectId, r.ProjectName))],
            SeverityCounts(counts.Where(c => c.Kind == FindingKind.Sca).Select(c => (c.Severity, c.Count))),
            SeverityCounts(counts.Where(c => c.Kind != FindingKind.Sca && c.IsSecurityHotspot).Select(c => (c.Severity, c.Count))),
            SeverityCounts(counts.Where(c => c.Kind != FindingKind.Sca && !c.IsSecurityHotspot && c.IsCodeSmell).Select(c => (c.Severity, c.Count))));
    }

    private static async Task<List<OverviewDay>> BuildOverviewTrendAsync(
        LydiusDbContext db,
        DateOnly firstDay,
        DateOnly today,
        int dayCount,
        DateTimeOffset windowStart,
        CancellationToken ct)
    {
        var mainAnalyses = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Branch!.IsMain && a.CreatedAt >= windowStart)
            .Select(a => new { a.Branch!.ProjectId, a.CreatedAt, Open = a.NewIssues + a.ExistingIssues - a.AdvisoryNewIssues - a.AdvisoryExistingIssues - a.HotspotNewIssues - a.HotspotExistingIssues - a.CodeSmellNewIssues - a.CodeSmellExistingIssues, Advisories = a.AdvisoryNewIssues + a.AdvisoryExistingIssues, Hotspots = a.HotspotNewIssues + a.HotspotExistingIssues, CodeSmells = a.CodeSmellNewIssues + a.CodeSmellExistingIssues })
            .ToListAsync(ct);
        var before = await db.Projects
            .AsNoTracking()
            .Select(p => db.Analyses
                .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.IsMain && a.CreatedAt < windowStart)
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Select(a => new { a.Branch!.ProjectId, Open = a.NewIssues + a.ExistingIssues - a.AdvisoryNewIssues - a.AdvisoryExistingIssues - a.HotspotNewIssues - a.HotspotExistingIssues - a.CodeSmellNewIssues - a.CodeSmellExistingIssues, Advisories = a.AdvisoryNewIssues + a.AdvisoryExistingIssues, Hotspots = a.HotspotNewIssues + a.HotspotExistingIssues, CodeSmells = a.CodeSmellNewIssues + a.CodeSmellExistingIssues })
                .FirstOrDefault())
            .ToListAsync(ct);
        var gates = await db.Analyses
            .AsNoTracking()
            .Where(a => a.CreatedAt >= windowStart)
            .Select(a => new { a.CreatedAt, a.GateStatus })
            .ToListAsync(ct);

        var open = before.Where(b => b is not null).ToDictionary(b => b!.ProjectId, b => b!.Open);
        var advisories = before.Where(b => b is not null).ToDictionary(b => b!.ProjectId, b => b!.Advisories);
        var hotspots = before.Where(b => b is not null).ToDictionary(b => b!.ProjectId, b => b!.Hotspots);
        var codeSmells = before.Where(b => b is not null).ToDictionary(b => b!.ProjectId, b => b!.CodeSmells);
        var mainByDay = mainAnalyses.OrderBy(a => a.CreatedAt).ToLookup(a => Day(a.CreatedAt));
        var gatesByDay = gates.ToLookup(g => Day(g.CreatedAt));
        var trend = new List<OverviewDay>(dayCount);
        for (var day = firstDay; day <= today; day = day.AddDays(1))
        {
            foreach (var analysis in mainByDay[day])
            {
                open[analysis.ProjectId] = analysis.Open;
                advisories[analysis.ProjectId] = analysis.Advisories;
                hotspots[analysis.ProjectId] = analysis.Hotspots;
                codeSmells[analysis.ProjectId] = analysis.CodeSmells;
            }

            var dayGates = gatesByDay[day].ToList();
            trend.Add(new OverviewDay(
                day,
                open.Values.Sum(),
                dayGates.Count(g => g.GateStatus == Core.Contracts.GateStatus.Passed),
                dayGates.Count(g => g.GateStatus == Core.Contracts.GateStatus.Failed),
                advisories.Values.Sum(),
                hotspots.Values.Sum(),
                codeSmells.Values.Sum()));
        }

        return trend;
    }
}
