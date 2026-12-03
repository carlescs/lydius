using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Analyses;

/// <summary>
/// Stores an uploaded analysis, compares it with a baseline and updates issue lifecycles.
/// Baseline: the branch's previous analysis; for a branch's first analysis, the latest analysis of the
/// project's main branch; none for the project's very first analysis on main.
/// </summary>
internal sealed class AnalysisService(LydiusDbContext db, TimeProvider time)
{
    private const int MaxMessageLength = 4000;

    /// <param name="dashboardUrl">Base URL of the dashboard, for links to the analysis; null when unknown.</param>
    public async Task<AnalysisUploadResponse> ProcessAsync(Guid projectId, AnalysisUploadRequest request, Uri? dashboardUrl, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var project = await db.Projects.SingleAsync(p => p.Id == projectId, ct);
        var branchName = request.Branch.Trim();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var branch = await GetOrCreateBranchAsync(project, branchName, now, ct);

        // Serialize uploads per branch: the diff and the issue updates assume nothing else changes them meanwhile.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({branch.Id.ToString()}, 0))", ct);

        var baseline = await FindBaselineAsync(project, branch, ct);
        var baselineFingerprints = baseline is null
            ? []
            : (await db.Findings.Where(f => f.AnalysisId == baseline.Id).Select(f => f.Fingerprint).Distinct().ToListAsync(ct))
                .ToHashSet(StringComparer.Ordinal);

        // One representative per fingerprint (the most severe) for counting, issues and the gate.
        var current = request.Findings
            .GroupBy(f => f.Fingerprint.ToLowerInvariant(), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.MaxBy(f => f.Severity)!, StringComparer.Ordinal);
        var newFingerprints = baseline is null
            ? new HashSet<string>(StringComparer.Ordinal)
            : current.Keys.Where(fp => !baselineFingerprints.Contains(fp)).ToHashSet(StringComparer.Ordinal);
        var fixedCount = baselineFingerprints.Count(fp => !current.ContainsKey(fp));

        var analysis = new Analysis
        {
            Id = Guid.CreateVersion7(now),
            BranchId = branch.Id,
            CommitSha = request.CommitSha.Trim().ToLowerInvariant(),
            CreatedAt = now,
            BaselineAnalysisId = baseline?.Id,
            GateReason = string.Empty,
            NewIssues = newFingerprints.Count,
            ExistingIssues = current.Count - newFingerprints.Count,
            FixedIssues = fixedCount,
            Findings = [.. request.Findings.Select(f => new FindingRecord
            {
                Fingerprint = f.Fingerprint.ToLowerInvariant(),
                RuleId = f.RuleId,
                Kind = f.Kind,
                Severity = f.Severity,
                FilePath = f.FilePath,
                Line = f.Line,
                EndLine = f.EndLine,
                SnippetStartLine = f.Snippet?.StartLine,
                Snippet = f.Snippet?.Text,
                Message = Truncate(f.Message),
                HelpUri = f.HelpUri?.AbsoluteUri,
                IsNew = newFingerprints.Contains(f.Fingerprint.ToLowerInvariant()),
            })],
            Dependencies = [.. request.Dependencies.Select(d => new DependencyRecord
            {
                Ecosystem = d.Ecosystem,
                Name = d.Name,
                Version = d.Version,
                IsDirect = d.IsDirect,
                ManifestPath = d.ManifestPath,
                DependsOn = [.. (d.DependsOn ?? []).Select(c => DependencyRecord.Key(c.Name, c.Version)).Distinct(StringComparer.Ordinal)],
            })],
        };
        db.Analyses.Add(analysis);

        var triaged = await UpdateIssuesAsync(project.Id, branch.Id, analysis.Id, current, ct);

        var newFailing = newFingerprints.Count(fp => current[fp].Severity >= QualityGate.FailAt && !triaged.Contains(fp));
        (analysis.GateStatus, analysis.GateReason) = QualityGate.Evaluate(baseline is not null, newFailing);

        var currentFingerprints = current.Keys.ToArray();
        var topFixed = baseline is null || fixedCount == 0
            ? []
            : await db.Findings
                .Where(f => f.AnalysisId == baseline.Id && !currentFingerprints.Contains(f.Fingerprint))
                .OrderByDescending(f => f.Severity).ThenBy(f => f.FilePath).ThenBy(f => f.Line)
                .Take(AnalysisSummary.MaxRows * 2) // a fingerprint can have several findings
                .Select(f => new { f.Fingerprint, Issue = new SummaryIssue(f.Severity, f.RuleId, f.FilePath, f.Line, f.Message, false) })
                .ToListAsync(ct);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var analysisUrl = dashboardUrl is null ? null : new Uri(dashboardUrl, $"analyses/{analysis.Id}");
        var summary = AnalysisSummary.Build(new SummaryInput(
            analysis.GateStatus,
            analysis.GateReason,
            baseline?.BranchName,
            baseline?.CommitSha,
            analysis.NewIssues,
            analysis.ExistingIssues,
            analysis.FixedIssues,
            [.. newFingerprints
                .Select(fp => (Fingerprint: fp, Finding: current[fp]))
                .OrderByDescending(x => x.Finding.Severity).ThenBy(x => x.Finding.FilePath, StringComparer.Ordinal).ThenBy(x => x.Finding.Line)
                .Take(AnalysisSummary.MaxRows)
                .Select(x => new SummaryIssue(x.Finding.Severity, x.Finding.RuleId, x.Finding.FilePath, x.Finding.Line, x.Finding.Message, triaged.Contains(x.Fingerprint)))],
            [.. topFixed.DistinctBy(f => f.Fingerprint).Select(f => f.Issue).Take(AnalysisSummary.MaxRows)],
            analysisUrl));

        return new AnalysisUploadResponse(
            analysis.Id,
            project.Name,
            branch.Name,
            baseline?.Id,
            baseline?.BranchName,
            baseline?.CommitSha,
            analysis.GateStatus,
            analysis.GateReason,
            analysis.NewIssues,
            analysis.ExistingIssues,
            analysis.FixedIssues,
            [.. newFingerprints.Order(StringComparer.Ordinal)],
            analysisUrl,
            summary);
    }

    private async Task<Branch> GetOrCreateBranchAsync(Project project, string name, DateTimeOffset now, CancellationToken ct)
    {
        // Insert-if-missing in one statement, so concurrent first uploads of a branch do not collide.
        var isMain = string.Equals(name, project.MainBranch, StringComparison.Ordinal);
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO branches ("Id", "ProjectId", "Name", "IsMain", "CreatedAt")
            VALUES ({Guid.CreateVersion7(now)}, {project.Id}, {name}, {isMain}, {now})
            ON CONFLICT ("ProjectId", "Name") DO NOTHING
            """,
            ct);
        return await db.Branches.SingleAsync(b => b.ProjectId == project.Id && b.Name == name, ct);
    }

    private sealed record Baseline(Guid Id, string BranchName, string CommitSha);

    private async Task<Baseline?> FindBaselineAsync(Project project, Branch branch, CancellationToken ct)
    {
        var previous = await LatestAnalysis(a => a.BranchId == branch.Id).FirstOrDefaultAsync(ct);
        if (previous is not null || branch.IsMain)
        {
            return previous;
        }

        return await LatestAnalysis(a => a.Branch!.ProjectId == project.Id && a.Branch.IsMain).FirstOrDefaultAsync(ct);

        IQueryable<Baseline> LatestAnalysis(System.Linq.Expressions.Expression<Func<Analysis, bool>> filter) =>
            db.Analyses
                .Where(filter)
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .Select(a => new Baseline(a.Id, a.Branch!.Name, a.CommitSha));
    }

    /// <summary>Opens, reopens and fixes the branch's issues. Returns fingerprints triaged as false positive or won't fix.</summary>
    private async Task<HashSet<string>> UpdateIssuesAsync(
        Guid projectId, Guid branchId, Guid analysisId, Dictionary<string, UploadedFinding> current, CancellationToken ct)
    {
        var issues = await db.Issues.Where(i => i.BranchId == branchId).ToDictionaryAsync(i => i.Fingerprint, StringComparer.Ordinal, ct);
        var triaged = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (fingerprint, finding) in current)
        {
            if (issues.TryGetValue(fingerprint, out var issue))
            {
                if (issue.Status is IssueStatus.FalsePositive or IssueStatus.WontFix)
                {
                    triaged.Add(fingerprint);
                }
                else if (issue.Status == IssueStatus.Fixed)
                {
                    issue.Status = IssueStatus.Open;
                    issue.FixedInAnalysisId = null;
                }
            }
            else
            {
                issue = new Issue
                {
                    Id = Guid.CreateVersion7(),
                    ProjectId = projectId,
                    BranchId = branchId,
                    Fingerprint = fingerprint,
                    RuleId = finding.RuleId,
                    FilePath = finding.FilePath,
                    Message = string.Empty,
                    Status = IssueStatus.Open,
                    FirstSeenAnalysisId = analysisId,
                };
                db.Issues.Add(issue);
            }

            issue.RuleId = finding.RuleId;
            issue.Severity = finding.Severity;
            issue.FilePath = finding.FilePath;
            issue.Message = Truncate(finding.Message);
            issue.LastSeenAnalysisId = analysisId;
        }

        foreach (var issue in issues.Values.Where(i => i.Status == IssueStatus.Open && !current.ContainsKey(i.Fingerprint)))
        {
            issue.Status = IssueStatus.Fixed;
            issue.FixedInAnalysisId = analysisId;
        }

        return triaged;
    }

    private static string Truncate(string message) =>
        message.Length <= MaxMessageLength ? message : message[..(MaxMessageLength - 1)] + "…";
}
