using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Analyses;

/// <summary>One fingerprint an analysis reports: its most severe finding, whether it is new and whether it is dismissed.</summary>
internal readonly record struct CountedIssue(bool IsNew, Severity Severity, bool Dismissed);

/// <summary>
/// An analysis's issue counts. Dismissed issues (false positive, won't fix) count for neither new nor existing, nor for the
/// quality gate; they are counted on their own (ADR 0033).
/// </summary>
internal readonly record struct IssueCounts(int New, int Existing, int Dismissed, int NewFailing)
{
    public static IssueCounts Of(IEnumerable<CountedIssue> issues)
    {
        int added = 0, existing = 0, dismissed = 0, failing = 0;
        foreach (var issue in issues)
        {
            if (issue.Dismissed)
            {
                dismissed++;
            }
            else if (issue.IsNew)
            {
                added++;
                failing += issue.Severity >= QualityGate.FailAt ? 1 : 0;
            }
            else
            {
                existing++;
            }
        }

        return new(added, existing, dismissed, failing);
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
            (analysis.GateStatus, analysis.GateReason) = QualityGate.Evaluate(analysis.BaselineAnalysisId is not null, counts.NewFailing);
        }
    }
}
