using Lydius.Api.Settings;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Analyses;

/// <summary>One fingerprint an analysis reports: its most severe finding, whether it is new and whether it is dismissed.</summary>
internal readonly record struct CountedIssue(bool IsNew, Severity Severity, bool Dismissed);

/// <summary>Non-dismissed issue counts split by <see cref="Severity"/>.</summary>
internal readonly record struct SeverityCounts(int Info, int Low, int Medium, int High, int Critical)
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
/// quality gate; they are counted on their own (ADR 0033).
/// </summary>
internal readonly record struct IssueCounts(
    int New,
    int Existing,
    int Dismissed,
    SeverityCounts NewBySeverity,
    SeverityCounts OpenBySeverity)
{
    public int Count(QualityGateCondition condition) => condition.Scope switch
    {
        QualityGateScope.New => NewBySeverity.Count(condition.Severity, condition.Match),
        QualityGateScope.Open => OpenBySeverity.Count(condition.Severity, condition.Match),
        _ => 0,
    };

    public static IssueCounts Of(IEnumerable<CountedIssue> issues)
    {
        int added = 0, existing = 0, dismissed = 0;
        SeverityCounts newBySeverity = default, openBySeverity = default;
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
            }
            else
            {
                existing++;
                openBySeverity = openBySeverity.Add(issue.Severity);
            }
        }

        return new(added, existing, dismissed, newBySeverity, openBySeverity);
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
            .Join(db.Analyses, f => f.AnalysisId, a => a.Id, (f, a) => new { f.AnalysisId, f.Fingerprint, f.IsNew, f.Severity, a.BranchId })
            .Select(x => new
            {
                x.AnalysisId,
                x.Fingerprint,
                x.IsNew,
                x.Severity,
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
                .Select(g => new CountedIssue(g.Any(r => r.IsNew), g.Max(r => r.Severity), g.Any(r => r.Dismissed))));
            analysis.NewIssues = counts.New;
            analysis.ExistingIssues = counts.Existing;
            analysis.DismissedIssues = counts.Dismissed;
            (analysis.GateStatus, analysis.GateReason) = QualityGate.Evaluate(
                analysis.BaselineAnalysisId is not null, counts, AnalysisCoverage.Totals(analysis), policy);
        }
    }
}
