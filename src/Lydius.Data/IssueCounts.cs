using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

/// <summary>One fingerprint an analysis reports: its most severe finding, whether it is new and whether it is dismissed.</summary>
public readonly record struct CountedIssue(bool IsNew, Severity Severity, bool Dismissed, bool IsAdvisory = false, bool IsHotspot = false, bool IsCodeSmell = false);

/// <summary>Non-dismissed issue counts split by <see cref="Severity"/>.</summary>
public readonly record struct SeverityCounts(int Info, int Low, int Medium, int High, int Critical)
{
    public SeverityCounts Add(Severity severity) => severity switch
    {
        Severity.Info => this with { Info = Info + 1 },
        Severity.Low => this with { Low = Low + 1 },
        Severity.Medium => this with { Medium = Medium + 1 },
        Severity.High => this with { High = High + 1 },
        Severity.Critical => this with { Critical = Critical + 1 },
        _ => this,
    };

    /// <summary>These counts without <paramref name="other"/>'s, for the code issues once the advisories, hotspots and code smells are known.</summary>
    public SeverityCounts Minus(SeverityCounts other) =>
        new(Info - other.Info, Low - other.Low, Medium - other.Medium, High - other.High, Critical - other.Critical);

    public int Count(Severity severity, QualityGateSeverityMatch match) => match switch
    {
        QualityGateSeverityMatch.Exact => severity switch
        {
            Severity.Info => Info,
            Severity.Low => Low,
            Severity.Medium => Medium,
            Severity.High => High,
            Severity.Critical => Critical,
            _ => 0,
        },
        QualityGateSeverityMatch.AtOrAbove => severity switch
        {
            Severity.Info => Info + Low + Medium + High + Critical,
            Severity.Low => Low + Medium + High + Critical,
            Severity.Medium => Medium + High + Critical,
            Severity.High => High + Critical,
            Severity.Critical => Critical,
            _ => 0,
        },
        _ => 0,
    };
}

/// <summary>
/// An analysis's issue counts. Dismissed issues (false positive, won't fix) count for neither new nor existing, nor for the
/// quality gate; they are counted on their own (ADR 0033). The totals include dependency advisories, security hotspots and
/// code smells; the <c>Advisory</c>, <c>Hotspot</c> and <c>CodeSmell</c> members are their respective parts of them (ADR 0057).
/// </summary>
public readonly record struct IssueCounts(
    int New,
    int Existing,
    int Dismissed,
    SeverityCounts NewBySeverity,
    SeverityCounts OpenBySeverity,
    int AdvisoryNew = 0,
    int AdvisoryExisting = 0,
    SeverityCounts AdvisoryNewBySeverity = default,
    SeverityCounts AdvisoryOpenBySeverity = default,
    int HotspotNew = 0,
    int HotspotExisting = 0,
    SeverityCounts HotspotNewBySeverity = default,
    SeverityCounts HotspotOpenBySeverity = default,
    int CodeSmellNew = 0,
    int CodeSmellExisting = 0,
    SeverityCounts CodeSmellNewBySeverity = default,
    SeverityCounts CodeSmellOpenBySeverity = default)
{
    public int Count(QualityGateCondition condition)
    {
        var (total, advisories, hotspots, codeSmells) = condition.Scope switch
        {
            QualityGateScope.New => (NewBySeverity, AdvisoryNewBySeverity, HotspotNewBySeverity, CodeSmellNewBySeverity),
            QualityGateScope.Open => (OpenBySeverity, AdvisoryOpenBySeverity, HotspotOpenBySeverity, CodeSmellOpenBySeverity),
            _ => (default(SeverityCounts), default(SeverityCounts), default(SeverityCounts), default(SeverityCounts)),
        };
        var counts = condition.Category switch
        {
            QualityGateCategory.Advisories => advisories,
            QualityGateCategory.Hotspots => hotspots,
            QualityGateCategory.CodeSmells => codeSmells,
            QualityGateCategory.Code => total.Minus(advisories).Minus(hotspots).Minus(codeSmells),
            _ => total,
        };
        return counts.Count(condition.Severity, condition.Match);
    }

    private struct CategoryCounts
    {
        public int New;
        public int Existing;
        public SeverityCounts NewBySeverity;
        public SeverityCounts OpenBySeverity;

        public void Add(bool isNew, Severity severity)
        {
            if (isNew)
            {
                New++;
                NewBySeverity = NewBySeverity.Add(severity);
            }
            else
            {
                Existing++;
            }

            OpenBySeverity = OpenBySeverity.Add(severity);
        }
    }

    public static IssueCounts Of(IEnumerable<CountedIssue> issues)
    {
        int dismissed = 0;
        CategoryCounts total = default, advisories = default, hotspots = default, codeSmells = default;
        foreach (var issue in issues)
        {
            if (issue.Dismissed)
            {
                dismissed++;
                continue;
            }

            total.Add(issue.IsNew, issue.Severity);
            if (issue.IsAdvisory)
            {
                advisories.Add(issue.IsNew, issue.Severity);
            }
            else if (issue.IsHotspot)
            {
                hotspots.Add(issue.IsNew, issue.Severity);
            }
            else if (issue.IsCodeSmell)
            {
                codeSmells.Add(issue.IsNew, issue.Severity);
            }
        }

        return new(
            total.New,
            total.Existing,
            dismissed,
            total.NewBySeverity,
            total.OpenBySeverity,
            advisories.New,
            advisories.Existing,
            advisories.NewBySeverity,
            advisories.OpenBySeverity,
            hotspots.New,
            hotspots.Existing,
            hotspots.NewBySeverity,
            hotspots.OpenBySeverity,
            codeSmells.New,
            codeSmells.Existing,
            codeSmells.NewBySeverity,
            codeSmells.OpenBySeverity);
    }

    /// <summary>
    /// Counts again, and evaluates the gate again, for every analysis of the project that reports one of the
    /// <paramref name="fingerprints"/>, after their issues were dismissed or reopened. Saves nothing; the caller does.
    /// </summary>
    public static async Task RecountAsync(LydiusDbContext db, Guid projectId, IReadOnlyCollection<string> fingerprints, CancellationToken ct)
    {
        var analyses = await db.Analyses
            .Where(a => a.Branch!.ProjectId == projectId && a.Findings.Any(f => fingerprints.Contains(f.Fingerprint)))
            .ToListAsync(ct);
        if (analyses.Count == 0)
        {
            return;
        }

        var projectGate = await db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId)
            .Select(p => p.QualityGate)
            .SingleAsync(ct);
        var policy = projectGate ?? await ServerSettingsStore.QualityGateAsync(db, ct);

        var ids = analyses.Select(a => a.Id).ToArray();
        var rows = await db.Findings
            .Where(f => ids.Contains(f.AnalysisId))
            .Join(db.Analyses, f => f.AnalysisId, a => a.Id, (f, a) => new { f.AnalysisId, f.Fingerprint, f.IsNew, f.Severity, f.Kind, f.IsSecurityHotspot, f.IsCodeSmell, a.BranchId })
            .Select(x => new
            {
                x.AnalysisId,
                x.Fingerprint,
                x.IsNew,
                x.Severity,
                IsAdvisory = x.Kind == FindingKind.Sca,
                IsHotspot = x.Kind != FindingKind.Sca && x.IsSecurityHotspot,
                IsCodeSmell = x.Kind != FindingKind.Sca && !x.IsSecurityHotspot && x.IsCodeSmell,
                Dismissed = db.Issues.Any(i => i.BranchId == x.BranchId && i.Fingerprint == x.Fingerprint
                    && (i.Status == IssueStatus.FalsePositive || i.Status == IssueStatus.WontFix)),
            })
            .Distinct()
            .ToListAsync(ct);
        var byAnalysis = rows.ToLookup(r => r.AnalysisId);

        foreach (var analysis in analyses)
        {
            var counts = Of(byAnalysis[analysis.Id]
                .GroupBy(r => r.Fingerprint, StringComparer.Ordinal)
                .Select(g => new CountedIssue(g.Any(r => r.IsNew), g.Max(r => r.Severity), g.Any(r => r.Dismissed), g.Any(r => r.IsAdvisory), g.Any(r => r.IsHotspot), g.Any(r => r.IsCodeSmell))));
            analysis.NewIssues = counts.New;
            analysis.ExistingIssues = counts.Existing;
            analysis.AdvisoryNewIssues = counts.AdvisoryNew;
            analysis.AdvisoryExistingIssues = counts.AdvisoryExisting;
            analysis.HotspotNewIssues = counts.HotspotNew;
            analysis.HotspotExistingIssues = counts.HotspotExisting;
            analysis.CodeSmellNewIssues = counts.CodeSmellNew;
            analysis.CodeSmellExistingIssues = counts.CodeSmellExisting;
            analysis.DismissedIssues = counts.Dismissed;
            (analysis.GateStatus, analysis.GateReason, analysis.GateFailures) = QualityGate.Evaluate(
                analysis.BaselineAnalysisId is not null, counts, AnalysisCoverage.Totals(analysis), policy);
        }
    }
}
