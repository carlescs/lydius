using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

/// <summary>One fingerprint an analysis reports: its most severe finding, whether it is new and whether it is dismissed.</summary>
public readonly record struct CountedIssue(bool IsNew, Severity Severity, bool Dismissed, bool IsAdvisory = false, bool IsHotspot = false);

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

    /// <summary>These counts without <paramref name="other"/>'s, for the code issues once the advisories and hotspots are known.</summary>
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
/// quality gate; they are counted on their own (ADR 0033). The totals include dependency advisories and security hotspots;
/// the <c>Advisory</c> and <c>Hotspot</c> members are their respective parts of them (ADR 0057).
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
    SeverityCounts HotspotOpenBySeverity = default)
{
    public int Count(QualityGateCondition condition)
    {
        var (total, advisories, hotspots) = condition.Scope switch
        {
            QualityGateScope.New => (NewBySeverity, AdvisoryNewBySeverity, HotspotNewBySeverity),
            QualityGateScope.Open => (OpenBySeverity, AdvisoryOpenBySeverity, HotspotOpenBySeverity),
            _ => (default(SeverityCounts), default(SeverityCounts), default(SeverityCounts)),
        };
        var counts = condition.Category switch
        {
            QualityGateCategory.Advisories => advisories,
            QualityGateCategory.Hotspots => hotspots,
            QualityGateCategory.Code => total.Minus(advisories).Minus(hotspots),
            _ => total,
        };
        return counts.Count(condition.Severity, condition.Match);
    }

    public static IssueCounts Of(IEnumerable<CountedIssue> issues)
    {
        int added = 0, existing = 0, dismissed = 0, advisoryNew = 0, advisoryExisting = 0, hotspotNew = 0, hotspotExisting = 0;
        SeverityCounts newBySeverity = default, openBySeverity = default, advisoryNewBySeverity = default, advisoryOpenBySeverity = default, hotspotNewBySeverity = default, hotspotOpenBySeverity = default;
        foreach (var issue in issues)
        {
            if (issue.Dismissed)
            {
                dismissed++;
            }
            else if (issue.IsNew)
            {
                added++;
                newBySeverity = newBySeverity.Add(issue.Severity);
                openBySeverity = openBySeverity.Add(issue.Severity);
                if (issue.IsAdvisory)
                {
                    advisoryNew++;
                    advisoryNewBySeverity = advisoryNewBySeverity.Add(issue.Severity);
                    advisoryOpenBySeverity = advisoryOpenBySeverity.Add(issue.Severity);
                }
                else if (issue.IsHotspot)
                {
                    hotspotNew++;
                    hotspotNewBySeverity = hotspotNewBySeverity.Add(issue.Severity);
                    hotspotOpenBySeverity = hotspotOpenBySeverity.Add(issue.Severity);
                }
            }
            else
            {
                existing++;
                openBySeverity = openBySeverity.Add(issue.Severity);
                if (issue.IsAdvisory)
                {
                    advisoryExisting++;
                    advisoryOpenBySeverity = advisoryOpenBySeverity.Add(issue.Severity);
                }
                else if (issue.IsHotspot)
                {
                    hotspotExisting++;
                    hotspotOpenBySeverity = hotspotOpenBySeverity.Add(issue.Severity);
                }
            }
        }

        return new(added, existing, dismissed, newBySeverity, openBySeverity, advisoryNew, advisoryExisting, advisoryNewBySeverity, advisoryOpenBySeverity, hotspotNew, hotspotExisting, hotspotNewBySeverity, hotspotOpenBySeverity);
    }

    /// <summary>
    /// Counts again, and evaluates the gate again, for every analysis of the project that reports
    /// <paramref name="fingerprint"/>, after its issues were dismissed or reopened. Saves nothing; the caller does.
    /// </summary>
    public static async Task RecountAsync(LydiusDbContext db, Guid projectId, string fingerprint, CancellationToken ct)
    {
        var analyses = await db.Analyses
            .Where(a => a.Branch!.ProjectId == projectId && a.Findings.Any(f => f.Fingerprint == fingerprint))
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
            .Join(db.Analyses, f => f.AnalysisId, a => a.Id, (f, a) => new { f.AnalysisId, f.Fingerprint, f.IsNew, f.Severity, f.Kind, f.IsSecurityHotspot, a.BranchId })
            .Select(x => new
            {
                x.AnalysisId,
                x.Fingerprint,
                x.IsNew,
                x.Severity,
                IsAdvisory = x.Kind == FindingKind.Sca,
                IsHotspot = x.Kind != FindingKind.Sca && x.IsSecurityHotspot,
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
                .Select(g => new CountedIssue(g.Any(r => r.IsNew), g.Max(r => r.Severity), g.Any(r => r.Dismissed), g.Any(r => r.IsAdvisory), g.Any(r => r.IsHotspot))));
            analysis.NewIssues = counts.New;
            analysis.ExistingIssues = counts.Existing;
            analysis.AdvisoryNewIssues = counts.AdvisoryNew;
            analysis.AdvisoryExistingIssues = counts.AdvisoryExisting;
            analysis.HotspotNewIssues = counts.HotspotNew;
            analysis.HotspotExistingIssues = counts.HotspotExisting;
            analysis.DismissedIssues = counts.Dismissed;
            (analysis.GateStatus, analysis.GateReason, analysis.GateFailures) = QualityGate.Evaluate(
                analysis.BaselineAnalysisId is not null, counts, AnalysisCoverage.Totals(analysis), policy);
        }
    }
}
