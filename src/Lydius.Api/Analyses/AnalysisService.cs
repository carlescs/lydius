using Lydius.Api.Settings;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Analyses;

/// <summary>
/// Stores an uploaded analysis, compares it with a baseline and updates issue lifecycles.
/// Baseline: for a merge request, the latest analysis of its target branch, so every scan of the request
/// answers for everything it introduces; otherwise (or while the target has no analysis) the branch's previous
/// analysis; for a branch's first analysis, the latest analysis of the project's main branch; none for the
/// project's very first analysis on main.
/// </summary>
internal sealed class AnalysisService(LydiusDbContext db, TimeProvider time, IRuleRegistry rules)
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

        // Rules the project turned off and paths it excluded count neither way: their findings are dropped (an older
        // CLI may still send them), and their findings in the baseline are not "fixed" (ADR 0020, 0060).
        var serverStates = await ServerSettingsStore.RuleStatesAsync(db, ct);
        var scope = new AnalysisScope(RuleSelection.DisabledRules(rules, serverStates, project.RuleStates), project.AnalysisExclusions);

        // Severities the server or the project gave rules replace the ones reported (ADR 0048), also from older CLIs.
        var severities = SeverityOverrides.Merge(await ServerSettingsStore.SeverityOverridesAsync(db, ct), project.SeverityOverrides);
        var findings = request.Findings
            .Where(f => scope.Includes(f.Kind, f.RuleId, f.FilePath))
            .Select(f => f with { Severity = severities.Apply(f.Kind, f.RuleId, f.Severity) })
            .ToList();

        var targetBranch = request.MergeRequest?.TargetBranch.Trim();
        var baseline = await FindBaselineAsync(project, branch, targetBranch, ct);
        var baselineFingerprints = await BaselineFingerprintsAsync(baseline, scope, ct);

        // One representative per fingerprint (the most severe) for counting, issues and the gate.
        var current = findings
            .GroupBy(f => f.Fingerprint.ToLowerInvariant(), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.MaxBy(f => f.Severity)!, StringComparer.Ordinal);

        // Still-open issues are not new even when the baseline lacks them: that happens when a rule that was
        // turned off is turned on again. For a merge request compared with its target branch, the target's
        // issues count: the request's own earlier scans must not hide what it introduces.
        var currentKeys = current.Keys.ToArray();
        var openOn = baseline is { IsTarget: true } ? baseline.BranchId : branch.Id;
        var stillOpen = (await db.Issues
                .Where(i => i.BranchId == openOn && i.Status == IssueStatus.Open && currentKeys.Contains(i.Fingerprint))
                .Select(i => i.Fingerprint)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);
        var newFingerprints = baseline is null
            ? new HashSet<string>(StringComparer.Ordinal)
            : current.Keys.Where(fp => !baselineFingerprints.Contains(fp) && !stillOpen.Contains(fp)).ToHashSet(StringComparer.Ordinal);
        var fixedFingerprints = baselineFingerprints.Where(fp => !current.ContainsKey(fp)).ToArray();
        var fixedCount = fixedFingerprints.Length;

        var blobsByHash = new Dictionary<string, string>(StringComparer.Ordinal);
        string? InternBlob(string? content)
        {
            if (content is null)
            {
                return null;
            }

            var hash = DependencySnapshotJson.Sha256Hex(content);
            blobsByHash.TryAdd(hash, content);
            return hash;
        }

        var findingRecords = findings.Select(f => new FindingRecord
        {
            Fingerprint = f.Fingerprint.ToLowerInvariant(),
            RuleId = f.RuleId,
            Kind = f.Kind,
            Severity = f.Severity,
            FilePath = f.FilePath,
            Line = f.Line,
            EndLine = f.EndLine,
            SnippetStartLine = f.Snippet?.StartLine,
            SnippetHash = InternBlob(f.Snippet?.Text),
            DependencyPathsHash = InternBlob(DependencyPathsJson.Serialize(f.DependencyPaths)),
            ComplexityHash = InternBlob(ComplexityJson.Serialize(f.Complexity)),
            Message = Truncate(f.Message),
            HelpUri = StoredHelpUri(f),
            IsNew = newFingerprints.Contains(f.Fingerprint.ToLowerInvariant()),
        }).ToList();

        var coverageExclusions = new PathExclusions([.. project.AnalysisExclusions, .. project.CoverageExclusions]);
        var coverage = AnalysisCoverageUpload.Against(AnalysisCoverageUpload.Without(request.Coverage, coverageExclusions), hasBaseline: baseline is not null);
        var coverageTotals = AnalysisCoverageUpload.TotalsOf(coverage);
        var coverageHash = coverage is null ? null : InternBlob(CoverageJson.Serialize(coverage));

        var architecture = AnalysisArchitecture.Without(request.ArchitectureMetrics, scope.ExcludedPaths);
        var architectureSummary = AnalysisArchitecture.SummaryOf(architecture);
        var architectureHash = architecture is null ? null : InternBlob(ArchitectureJson.Serialize(architecture));

        await ContentBlobs.EnsureAsync(db, blobsByHash, ct);
        var dependencySnapshotId = await EnsureDependencySnapshotAsync(request.Dependencies, ct);

        var analysis = new Analysis
        {
            Id = Guid.CreateVersion7(now),
            BranchId = branch.Id,
            CommitSha = request.CommitSha.Trim().ToLowerInvariant(),
            CreatedAt = now,
            BaselineAnalysisId = baseline?.Id,
            MergeRequestId = request.MergeRequest?.Id.Trim(),
            TargetBranch = targetBranch,
            MergeRequestTitle = TrimmedOrNull(request.MergeRequest?.Title),
            MergeRequestUrl = TrimmedOrNull(request.MergeRequest?.Url),
            GateReason = string.Empty,
            FixedIssues = fixedCount,
            DependencySnapshotId = dependencySnapshotId,
            Findings = findingRecords,
            CoverageHash = coverageHash,
            ArchitectureMetricsHash = architectureHash,
        };
        AnalysisCoverage.Store(analysis, coverageTotals);
        AnalysisArchitecture.Store(analysis, architectureSummary);
        db.Analyses.Add(analysis);

        // Dismissed issues count for nothing: neither new nor existing, nor for the gate (ADR 0033).
        var dismissed = await UpdateIssuesAsync(project.Id, branch.Id, analysis.Id, current, scope, ct);
        var counts = IssueCounts.Of(current.Select(c => new CountedIssue(newFingerprints.Contains(c.Key), c.Value.Severity, dismissed.Contains(c.Key), c.Value.Kind == FindingKind.Sca)));
        analysis.NewIssues = counts.New;
        analysis.ExistingIssues = counts.Existing;
        analysis.AdvisoryNewIssues = counts.AdvisoryNew;
        analysis.AdvisoryExistingIssues = counts.AdvisoryExisting;
        analysis.DismissedIssues = counts.Dismissed;
        var qualityGate = project.QualityGate ?? await ServerSettingsStore.QualityGateAsync(db, ct);
        (analysis.GateStatus, analysis.GateReason, analysis.GateFailures) = QualityGate.Evaluate(baseline is not null, counts, coverageTotals, qualityGate);
        var counted = newFingerprints.Where(fp => !dismissed.Contains(fp)).ToHashSet(StringComparer.Ordinal);

        IReadOnlyList<SummaryIssue> topFixed = [];
        IReadOnlyList<FixedFindingCode> fixedCode = [];
        if (baseline is not null && fixedCount > 0)
        {
            topFixed = await TopFixedAsync(baseline.Id, fixedFingerprints, ct);
            fixedCode = await FixedCodeAsync(baseline.Id, fixedFingerprints, ct);
        }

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
            analysis.DismissedIssues,
            [.. counted
                .Select(fp => current[fp])
                .OrderByDescending(f => f.Severity).ThenBy(f => f.FilePath, StringComparer.Ordinal).ThenBy(f => f.Line)
                .Take(AnalysisSummary.MaxRows)
                .Select(f => new SummaryIssue(f.Severity, f.RuleId, f.FilePath, f.Line, f.Message))],
            topFixed,
            analysisUrl,
            coverageTotals,
            AnalysisCoverageUpload.UncoveredNewCode(coverage)));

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
            [.. counted.Order(StringComparer.Ordinal)],
            analysisUrl,
            summary,
            analysis.DismissedIssues,
            fixedCode,
            coverageTotals,
            analysis.AdvisoryNewIssues,
            analysis.AdvisoryExistingIssues,
            architectureSummary);
    }

    /// <summary>
    /// The analysis an upload for <paramref name="branchName"/> (into <paramref name="targetBranch"/> for a merge request)
    /// would be compared with now; null when there is none (ADR 0051).
    /// </summary>
    public async Task<ProjectBaselineResponse?> BaselineForAsync(Guid projectId, string branchName, string? targetBranch, CancellationToken ct)
    {
        var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == projectId, ct);
        var name = branchName.Trim();
        var branch = await db.Branches.AsNoTracking().SingleOrDefaultAsync(b => b.ProjectId == projectId && b.Name == name, ct)
            ?? new Branch { Id = Guid.Empty, ProjectId = projectId, Name = name, IsMain = string.Equals(name, project.MainBranch, StringComparison.Ordinal) };
        var baseline = await FindBaselineAsync(project, branch, string.IsNullOrWhiteSpace(targetBranch) ? null : targetBranch.Trim(), ct);
        return baseline is null ? null : new ProjectBaselineResponse(baseline.Id, baseline.BranchName, baseline.CommitSha);
    }

    /// <summary>The fingerprints of the baseline's findings, leaving out rules the project turned off and paths it excluded.</summary>
    private async Task<HashSet<string>> BaselineFingerprintsAsync(Baseline? baseline, AnalysisScope scope, CancellationToken ct)
    {
        if (baseline is null)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        return (await db.Findings.Where(f => f.AnalysisId == baseline.Id).Select(f => new { f.Fingerprint, f.Kind, f.RuleId, f.FilePath }).Distinct().ToListAsync(ct))
            .Where(f => scope.Includes(f.Kind, f.RuleId, f.FilePath))
            .Select(f => f.Fingerprint)
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>The most severe fixed issues for the summary, one per fingerprint.</summary>
    private async Task<IReadOnlyList<SummaryIssue>> TopFixedAsync(Guid baselineId, string[] fixedFingerprints, CancellationToken ct)
    {
        var rows = await db.Findings
            .Where(f => f.AnalysisId == baselineId && fixedFingerprints.Contains(f.Fingerprint))
            .OrderByDescending(f => f.Severity).ThenBy(f => f.FilePath).ThenBy(f => f.Line)
            .Take(AnalysisSummary.MaxRows * 2) // a fingerprint can have several findings
            .Select(f => new { f.Fingerprint, Issue = new SummaryIssue(f.Severity, f.RuleId, f.FilePath, f.Line, f.Message) })
            .ToListAsync(ct);
        return [.. rows.DistinctBy(f => f.Fingerprint).Select(f => f.Issue).Take(AnalysisSummary.MaxRows)];
    }

    /// <summary>
    /// The code of what was fixed, which goes back to the CLI: it finds where that code is now and uploads it (ADR 0041).
    /// Not for secrets: what replaced a secret is not worth the risk of uploading part of it.
    /// </summary>
    private async Task<IReadOnlyList<FixedFindingCode>> FixedCodeAsync(Guid baselineId, string[] fixedFingerprints, CancellationToken ct)
    {
        var rows = await db.Findings
            .AsNoTracking()
            .Where(f => f.AnalysisId == baselineId && fixedFingerprints.Contains(f.Fingerprint)
                && f.Kind != FindingKind.Secret && f.SnippetBlob != null && f.SnippetStartLine != null)
            .OrderByDescending(f => f.Severity).ThenBy(f => f.FilePath).ThenBy(f => f.Line).ThenBy(f => f.Id)
            .Take(FixedFindingCode.MaxFixes)
            .Select(f => new { f.Id, f.RuleId, f.FilePath, f.Line, f.EndLine, Start = f.SnippetStartLine!.Value, f.SnippetBlob!.Content })
            .ToListAsync(ct);
        return [.. rows.Select(f => new FixedFindingCode(f.Id, f.RuleId, f.FilePath, f.Line, f.EndLine, new CodeSnippet(f.Start, f.Content)))];
    }

    private static string? TrimmedOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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

    /// <param name="IsTarget">The baseline is the latest analysis of the merge request's target branch.</param>
    private sealed record Baseline(Guid Id, Guid BranchId, string BranchName, string CommitSha, bool IsTarget = false);

    private async Task<Baseline?> FindBaselineAsync(Project project, Branch branch, string? targetBranch, CancellationToken ct)
    {
        if (targetBranch is not null)
        {
            var target = await LatestAnalysis(a => a.Branch!.ProjectId == project.Id && a.Branch.Name == targetBranch).FirstOrDefaultAsync(ct);
            if (target is not null)
            {
                return target with { IsTarget = true };
            }
        }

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
                .Select(a => new Baseline(a.Id, a.BranchId, a.Branch!.Name, a.CommitSha, false));
    }

    /// <summary>
    /// Opens, reopens and fixes the branch's issues; issues of rules turned off or in excluded paths stay as they are.
    /// Returns the fingerprints dismissed as false positive or won't fix. A dismissal covers its fingerprint on every
    /// branch of the project (ADR 0033), so a new issue takes the dismissal its fingerprint has elsewhere.
    /// </summary>
    private async Task<HashSet<string>> UpdateIssuesAsync(
        Guid projectId, Guid branchId, Guid analysisId, Dictionary<string, UploadedFinding> current, AnalysisScope scope, CancellationToken ct)
    {
        var issues = await db.Issues.Where(i => i.BranchId == branchId).ToDictionaryAsync(i => i.Fingerprint, StringComparer.Ordinal, ct);
        var triaged = new HashSet<string>(StringComparer.Ordinal);

        var unseen = current.Keys.Where(fp => !issues.ContainsKey(fp)).ToArray();
        var inherited = await DismissalsElsewhereAsync(projectId, branchId, unseen, ct);

        foreach (var fingerprint in current.Keys)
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
                issue = NewIssue(projectId, branchId, analysisId, fingerprint, inherited.GetValueOrDefault(fingerprint));
                if (issue.Status != IssueStatus.Open)
                {
                    triaged.Add(fingerprint);
                }

                db.Issues.Add(issue);
            }

            issue.LastSeenAnalysisId = analysisId;
        }

        var gone = issues.Values.Where(i => i.Status == IssueStatus.Open && !current.ContainsKey(i.Fingerprint)).ToList();
        var suspended = await SuspendedAsync(gone, scope, ct);
        foreach (var issue in gone.Where(i => !suspended.Contains(i.Fingerprint)))
        {
            issue.Status = IssueStatus.Fixed;
            issue.FixedInAnalysisId = analysisId;
        }

        return triaged;
    }

    /// <summary>
    /// The latest dismissal of each fingerprint on another branch of the project. A new issue takes it, so a false
    /// positive dismissed on a merge request stays dismissed on the branch it is merged into (ADR 0032, 0033).
    /// </summary>
    private async Task<Dictionary<string, Issue>> DismissalsElsewhereAsync(Guid projectId, Guid branchId, string[] fingerprints, CancellationToken ct)
    {
        if (fingerprints.Length == 0)
        {
            return [];
        }

        var dismissed = await db.Issues
            .AsNoTracking()
            .Where(i => i.ProjectId == projectId && i.BranchId != branchId && fingerprints.Contains(i.Fingerprint)
                && (i.Status == IssueStatus.FalsePositive || i.Status == IssueStatus.WontFix))
            .ToListAsync(ct);
        return dismissed
            .GroupBy(i => i.Fingerprint, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.MaxBy(i => i.DismissedAt ?? DateTimeOffset.MinValue)!, StringComparer.Ordinal);
    }

    /// <summary>A new open issue, or dismissed like <paramref name="dismissal"/> when its fingerprint is dismissed elsewhere.</summary>
    private static Issue NewIssue(Guid projectId, Guid branchId, Guid analysisId, string fingerprint, Issue? dismissal) => new()
    {
        Id = Guid.CreateVersion7(),
        ProjectId = projectId,
        BranchId = branchId,
        Fingerprint = fingerprint,
        Status = dismissal?.Status ?? IssueStatus.Open,
        FirstSeenAnalysisId = analysisId,
        DismissedAt = dismissal?.DismissedAt,
        DismissedBy = dismissal?.DismissedBy,
        DismissalComment = dismissal?.DismissalComment,
        DismissedInAnalysisId = dismissal?.DismissedInAnalysisId,
    };

    private async Task<long?> EnsureDependencySnapshotAsync(IReadOnlyList<UploadedDependency> dependencies, CancellationToken ct)
    {
        if (dependencies.Count == 0)
        {
            return null;
        }

        var (hash, json) = DependencySnapshotJson.SerializeCanonical(dependencies);
        var existingIds = await db.Database
            .SqlQuery<long>($"SELECT \"Id\" AS \"Value\" FROM dependency_snapshots WHERE \"Hash\" = {hash} FOR KEY SHARE")
            .ToListAsync(ct);
        if (existingIds.Count > 0)
        {
            return existingIds[0];
        }

        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO dependency_snapshots ("Hash", "DependenciesJson")
            VALUES ({hash}, {json}::jsonb)
            ON CONFLICT ("Hash") DO NOTHING
            """,
            ct);

        var insertedIds = await db.Database
            .SqlQuery<long>($"SELECT \"Id\" AS \"Value\" FROM dependency_snapshots WHERE \"Hash\" = {hash} FOR KEY SHARE")
            .ToListAsync(ct);
        return insertedIds.Single();
    }

    private string? StoredHelpUri(UploadedFinding finding)
    {
        if (finding.HelpUri is null)
        {
            return null;
        }

        var defaultUri = rules.DefaultHelpUri(finding.Kind, finding.RuleId);
        return string.Equals(finding.HelpUri.AbsoluteUri, defaultUri, StringComparison.Ordinal)
            ? null
            : finding.HelpUri.AbsoluteUri;
    }

    /// <summary>
    /// Fingerprints among <paramref name="issues"/> whose rule is turned off or whose path is excluded. Issues do not
    /// store their kind (advisory findings carry the advisory id) or path, so they come from the finding they were last seen as.
    /// </summary>
    private async Task<HashSet<string>> SuspendedAsync(List<Issue> issues, AnalysisScope scope, CancellationToken ct)
    {
        if (scope.IsEverything || issues.Count == 0)
        {
            return [];
        }

        var analyses = issues.Select(i => i.LastSeenAnalysisId).Distinct().ToArray();
        var fingerprints = issues.Select(i => i.Fingerprint).ToArray();
        var seen = await db.Findings
            .Where(f => analyses.Contains(f.AnalysisId) && fingerprints.Contains(f.Fingerprint))
            .Select(f => new { f.Fingerprint, f.Kind, f.RuleId, f.FilePath })
            .Distinct()
            .ToListAsync(ct);
        return seen
            .Where(f => !scope.Includes(f.Kind, f.RuleId, f.FilePath))
            .Select(f => f.Fingerprint)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static string Truncate(string message) =>
        message.Length <= MaxMessageLength ? message : message[..(MaxMessageLength - 1)] + "…";
}
