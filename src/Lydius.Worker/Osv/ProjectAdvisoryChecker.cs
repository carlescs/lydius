using System.Text.Json;
using Lydius.Analyzers.Sca;
using Lydius.Analyzers.Sca.Matching;
using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Worker.Osv;

internal sealed record ProjectCheckResult(int ProjectsUpdated, int NewAdvisories, IReadOnlyList<Guid> CreatedAnalysisIds)
{
    public static ProjectCheckResult Empty { get; } = new(0, 0, []);
}

/// <summary>
/// Checks newly synced OSV advisories against each project's latest main-branch dependency snapshot, creating a new
/// analysis snapshot when a project's SCA findings change.
/// </summary>
internal sealed partial class ProjectAdvisoryChecker(
    LydiusDbContext db, TimeProvider time, ILogger<ProjectAdvisoryChecker> logger)
{
    private const int MaxMessageLength = 4000;

    public Task<ProjectCheckResult> CheckIncrementalAsync(
        Ecosystem ecosystem, IReadOnlyCollection<string> changedAdvisoryIds, CancellationToken ct) =>
        changedAdvisoryIds.Count == 0
            ? Task.FromResult(ProjectCheckResult.Empty)
            : CheckCoreAsync(ecosystem, changedAdvisoryIds.ToHashSet(StringComparer.Ordinal), ct);

    public Task<ProjectCheckResult> CheckFullAsync(Ecosystem ecosystem, CancellationToken ct) =>
        CheckCoreAsync(ecosystem, changedAdvisoryIds: null, ct);

    private async Task<ProjectCheckResult> CheckCoreAsync(
        Ecosystem ecosystem, HashSet<string>? changedAdvisoryIds, CancellationToken ct)
    {
        var serverStates = await ServerSettingsStore.RuleStatesAsync(db, ct);
        var serverGate = await ServerSettingsStore.QualityGateAsync(db, ct);

        var candidates = await db.Projects
            .AsNoTracking()
            .Select(p => new
            {
                Project = p,
                MainBranch = p.Branches
                    .Where(b => b.IsMain)
                    .Select(b => new
                    {
                        b.Id,
                        b.Name,
                        Latest = db.Analyses
                            .Where(a => a.BranchId == b.Id)
                            .OrderByDescending(a => a.CreatedAt)
                            .ThenByDescending(a => a.Id)
                            .Select(a => new
                            {
                                a.Id,
                                a.DependencySnapshotId,
                            })
                            .FirstOrDefault(),
                    })
                    .FirstOrDefault(),
            })
            .Where(x => x.MainBranch != null && x.MainBranch.Latest != null && x.MainBranch.Latest.DependencySnapshotId != null)
            .ToListAsync(ct);

        var active = candidates
            .Where(x => IsScaEnabled(serverStates, x.Project.RuleStates))
            .ToList();
        if (active.Count == 0)
        {
            return ProjectCheckResult.Empty;
        }

        var snapshotIds = active.Select(x => x.MainBranch!.Latest!.DependencySnapshotId!.Value).Distinct().ToList();
        var snapshots = await db.DependencySnapshots
            .AsNoTracking()
            .Where(s => snapshotIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.DependenciesJson, ct);

        var changedArray = changedAdvisoryIds?.ToArray();
        var projectsUpdated = 0;
        var newAdvisories = 0;
        var createdIds = new List<Guid>();

        foreach (var item in active)
        {
            var project = item.Project;
            var branch = item.MainBranch!;
            var latest = branch.Latest!;
            if (!snapshots.TryGetValue(latest.DependencySnapshotId!.Value, out var depsJson))
            {
                continue;
            }

            var snapshotDeps = DependencySnapshotJson.Deserialize(depsJson);
            var exclusions = new PathExclusions(project.AnalysisExclusions);
            var ecoDeps = snapshotDeps
                .Where(d => d.Ecosystem == ecosystem && !exclusions.IsExcluded(d.ManifestPath))
                .ToList();
            if (ecoDeps.Count == 0)
            {
                continue;
            }

            var ecoManifestPaths = ecoDeps.Select(d => d.ManifestPath).ToHashSet(StringComparer.Ordinal);
            var normalizedNames = ecoDeps
                .Select(d => ecosystem.NormalizePackageName(d.Name))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (changedArray is not null)
            {
                var hasPackageMatch = await db.AdvisoryPackages
                    .AsNoTracking()
                    .AnyAsync(p => p.Ecosystem == ecosystem && normalizedNames.Contains(p.Name) && changedArray.Contains(p.AdvisoryId), ct);
                if (!hasPackageMatch)
                {
                    var hasExistingMatch = await db.Findings
                        .AsNoTracking()
                        .AnyAsync(f => f.AnalysisId == latest.Id && f.Kind == FindingKind.Sca
                            && ecoManifestPaths.Contains(f.FilePath) && changedArray.Contains(f.RuleId), ct);
                    if (!hasExistingMatch)
                    {
                        continue;
                    }
                }
            }

            var newEcoFindings = await EvaluateFindingsAsync(ecosystem, ecoDeps, normalizedNames, ct);
            var existingEcoFindings = await db.Findings
                .AsNoTracking()
                .Where(f => f.AnalysisId == latest.Id && f.Kind == FindingKind.Sca && ecoManifestPaths.Contains(f.FilePath))
                .Select(f => new { f.Fingerprint, f.Severity, f.Message })
                .ToListAsync(ct);

            var existingSet = existingEcoFindings
                .Select(f => (f.Fingerprint, f.Severity, f.Message))
                .ToHashSet();
            var newSet = newEcoFindings
                .Select(f => (f.Fingerprint.Value.ToLowerInvariant(), f.Severity, Truncate(f.Message)))
                .ToHashSet();
            if (existingSet.SetEquals(newSet))
            {
                continue;
            }

            var qualityGate = project.QualityGate ?? serverGate;
            var created = await CreateSnapshotAsync(
                project, branch.Id, latest.Id, ecoManifestPaths, exclusions, newEcoFindings, qualityGate, ct);
            if (created is not null)
            {
                projectsUpdated++;
                newAdvisories += created.Value.NewAdvisoryCount;
                createdIds.Add(created.Value.AnalysisId);
                LogProjectUpdated(logger, project.Name, ecosystem, created.Value.NewAdvisoryCount, created.Value.AnalysisId);
            }
        }

        return new ProjectCheckResult(projectsUpdated, newAdvisories, createdIds);
    }

    private async Task<IReadOnlyList<Finding>> EvaluateFindingsAsync(
        Ecosystem ecosystem,
        List<SnapshotDependency> ecoDeps,
        List<string> normalizedNames,
        CancellationToken ct)
    {
        var candidates = (await db.AdvisoryPackages
                .AsNoTracking()
                .Where(p => p.Ecosystem == ecosystem && normalizedNames.Contains(p.Name) && p.Advisory!.Withdrawn == null)
                .Select(p => new
                {
                    p.Name,
                    p.AffectedJson,
                    p.Advisory!.Id,
                    p.Advisory.Summary,
                    p.Advisory.Severity,
                    p.Advisory.Aliases,
                })
                .ToListAsync(ct))
            .Select(c => (c.Name, Affected: JsonSerializer.Deserialize<OsvAffected>(c.AffectedJson, OsvJson.Options)!, c.Id, c.Summary, c.Severity, c.Aliases))
            .ToLookup(c => c.Name, StringComparer.Ordinal);

        var packageVersions = ecoDeps
            .Select(d => new PackageVersion(ecosystem, ecosystem.NormalizePackageName(d.Name), d.Version))
            .Distinct()
            .ToList();

        var matches = new List<AdvisoryMatch>();
        foreach (var package in packageVersions)
        {
            var hits = candidates[package.Name]
                .Select(c => (Candidate: c, Result: AffectedVersionMatcher.Evaluate(ecosystem, c.Affected, package.Version)))
                .Where(x => x.Result.IsAffected)
                .GroupBy(x => x.Candidate.Id, StringComparer.Ordinal);

            foreach (var hit in hits)
            {
                var advisory = hit.First().Candidate;
                matches.Add(new AdvisoryMatch(
                    package,
                    advisory.Id,
                    advisory.Summary,
                    advisory.Severity,
                    advisory.Aliases,
                    AffectedVersionMatcher.OrderVersions(ecosystem, hit.SelectMany(x => x.Result.FixedVersions))));
            }
        }

        var dependencies = ecoDeps
            .Select(d => new Dependency(d.Ecosystem, d.Name, d.Version, d.IsDirect, d.ManifestPath))
            .ToList();
        var graphs = BuildGraphs(ecoDeps);
        return ScaAnalyzer.BuildFindings(dependencies, graphs, matches);
    }

    private static Dictionary<string, DependencyGraph> BuildGraphs(List<SnapshotDependency> ecoDeps)
    {
        var graphs = new Dictionary<string, DependencyGraph>(StringComparer.Ordinal);
        foreach (var byManifest in ecoDeps.GroupBy(d => d.ManifestPath, StringComparer.Ordinal))
        {
            var graph = new DependencyGraph();
            var byKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var items = byManifest.ToList();
            var nodeIds = new int[items.Count];

            for (var i = 0; i < items.Count; i++)
            {
                var dep = items[i];
                var id = graph.AddNode(dep.Ecosystem, dep.Name, dep.Version, isRoot: dep.IsDirect);
                nodeIds[i] = id;
                var key = DependencySnapshot.Key(dep.Name, dep.Version);
                if (!byKey.TryGetValue(key, out var list))
                {
                    list = [];
                    byKey[key] = list;
                }

                list.Add(id);
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].DependsOn is not { Count: > 0 } dependsOn)
                {
                    continue;
                }

                foreach (var targetKey in dependsOn)
                {
                    if (byKey.TryGetValue(targetKey, out var targets))
                    {
                        foreach (var targetId in targets)
                        {
                            graph.AddEdge(nodeIds[i], targetId);
                        }
                    }
                }
            }

            graphs[byManifest.Key] = graph;
        }

        return graphs;
    }

    private async Task<(Guid AnalysisId, int NewAdvisoryCount)?> CreateSnapshotAsync(
        Project project,
        Guid branchId,
        Guid expectedLatestId,
        HashSet<string> ecoManifestPaths,
        PathExclusions exclusions,
        IReadOnlyList<Finding> newEcoFindings,
        QualityGatePolicy qualityGate,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Same lock as AnalysisService.ProcessAsync so concurrent CI uploads on this branch never race.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({branchId.ToString()}, 0))", ct);

        var latest = await db.Analyses
            .AsNoTracking()
            .Where(a => a.BranchId == branchId)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .FirstOrDefaultAsync(ct);
        if (latest is null || latest.Id != expectedLatestId)
        {
            return null;
        }

        var latestFindings = await db.Findings
            .AsNoTracking()
            .Where(f => f.AnalysisId == latest.Id)
            .ToListAsync(ct);

        var baselineFingerprints = latestFindings
            .Where(f => !exclusions.IsExcluded(f.FilePath))
            .Select(f => f.Fingerprint)
            .ToHashSet(StringComparer.Ordinal);

        var carriedFindings = latestFindings
            .Where(f => !(f.Kind == FindingKind.Sca && ecoManifestPaths.Contains(f.FilePath)))
            .ToList();

        // One representative per fingerprint (most severe) for issue lifecycle, counting, and the gate.
        var current = new Dictionary<string, (Severity Severity, bool IsAdvisory)>(StringComparer.Ordinal);
        void Track(string fingerprint, Severity severity, bool isAdvisory)
        {
            if (!current.TryGetValue(fingerprint, out var existing) || severity > existing.Severity)
            {
                current[fingerprint] = (severity, isAdvisory);
            }
        }

        foreach (var f in carriedFindings)
        {
            Track(f.Fingerprint, f.Severity, f.Kind == FindingKind.Sca);
        }

        foreach (var f in newEcoFindings)
        {
            Track(f.Fingerprint.Value.ToLowerInvariant(), f.Severity, true);
        }

        var currentKeys = current.Keys.ToArray();
        var stillOpen = (await db.Issues
                .Where(i => i.BranchId == branchId && i.Status == IssueStatus.Open && currentKeys.Contains(i.Fingerprint))
                .Select(i => i.Fingerprint)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);

        var newFingerprints = current.Keys
            .Where(fp => !baselineFingerprints.Contains(fp) && !stillOpen.Contains(fp))
            .ToHashSet(StringComparer.Ordinal);
        var fixedCount = baselineFingerprints.Count(fp => !current.ContainsKey(fp));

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

        var findingRecords = new List<FindingRecord>(carriedFindings.Count + newEcoFindings.Count);
        foreach (var f in carriedFindings)
        {
            findingRecords.Add(new FindingRecord
            {
                Fingerprint = f.Fingerprint,
                RuleId = f.RuleId,
                Kind = f.Kind,
                Severity = f.Severity,
                FilePath = f.FilePath,
                Line = f.Line,
                EndLine = f.EndLine,
                SnippetStartLine = f.SnippetStartLine,
                SnippetHash = f.SnippetHash,
                DependencyPathsHash = f.DependencyPathsHash,
                ComplexityHash = f.ComplexityHash,
                Message = f.Message,
                HelpUri = f.HelpUri,
                IsNew = newFingerprints.Contains(f.Fingerprint),
            });
        }

        foreach (var f in newEcoFindings)
        {
            var fp = f.Fingerprint.Value.ToLowerInvariant();
            findingRecords.Add(new FindingRecord
            {
                Fingerprint = fp,
                RuleId = f.RuleId,
                Kind = FindingKind.Sca,
                Severity = f.Severity,
                FilePath = f.Location.FilePath,
                DependencyPathsHash = InternBlob(DependencyPathsJson.Serialize(f.DependencyPaths)),
                Message = Truncate(f.Message),
                HelpUri = null,
                IsNew = newFingerprints.Contains(fp),
            });
        }

        await ContentBlobs.EnsureAsync(db, blobsByHash, ct);

        var now = time.GetUtcNow();
        var analysis = new Analysis
        {
            Id = Guid.CreateVersion7(now),
            BranchId = branchId,
            CommitSha = latest.CommitSha,
            CreatedAt = now,
            BaselineAnalysisId = latest.Id,
            GateReason = string.Empty,
            FixedIssues = fixedCount,
            DependencySnapshotId = latest.DependencySnapshotId,
            Findings = findingRecords,
            CoverageHash = latest.CoverageHash,
            ArchitectureModuleCount = latest.ArchitectureModuleCount,
            ArchitectureTypeCount = latest.ArchitectureTypeCount,
            ArchitectureAvgInstability = latest.ArchitectureAvgInstability,
            ArchitectureAvgDistance = latest.ArchitectureAvgDistance,
            ArchitectureMaxDistance = latest.ArchitectureMaxDistance,
            ArchitectureMaxCoupling = latest.ArchitectureMaxCoupling,
            ArchitectureMaxLcom4 = latest.ArchitectureMaxLcom4,
            ArchitectureLowCohesionTypes = latest.ArchitectureLowCohesionTypes,
            ArchitectureMetricsHash = latest.ArchitectureMetricsHash,
        };
        AnalysisCoverage.Store(analysis, AnalysisCoverage.Totals(latest));
        db.Analyses.Add(analysis);

        var dismissed = await UpdateIssuesAsync(project.Id, branchId, analysis.Id, current, exclusions, ct);
        var counts = IssueCounts.Of(current.Select(c => new CountedIssue(newFingerprints.Contains(c.Key), c.Value.Severity, dismissed.Contains(c.Key), c.Value.IsAdvisory)));
        analysis.NewIssues = counts.New;
        analysis.ExistingIssues = counts.Existing;
        analysis.AdvisoryNewIssues = counts.AdvisoryNew;
        analysis.AdvisoryExistingIssues = counts.AdvisoryExisting;
        analysis.DismissedIssues = counts.Dismissed;
        (analysis.GateStatus, analysis.GateReason, analysis.GateFailures) = QualityGate.Evaluate(
            hasBaseline: true, counts, AnalysisCoverage.Totals(latest), qualityGate);

        await db.SaveChangesAsync(ct);
        await db.NotifyAdvisoryAnalysisAsync(analysis.Id, ct);
        await transaction.CommitAsync(ct);
        db.ChangeTracker.Clear();

        var newEcoAdvisoryCount = newEcoFindings
            .Select(f => f.Fingerprint.Value.ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .Count(fp => newFingerprints.Contains(fp) && !dismissed.Contains(fp));

        return (analysis.Id, newEcoAdvisoryCount);
    }

    private async Task<HashSet<string>> UpdateIssuesAsync(
        Guid projectId,
        Guid branchId,
        Guid analysisId,
        Dictionary<string, (Severity Severity, bool IsAdvisory)> current,
        PathExclusions exclusions,
        CancellationToken ct)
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
                var dismissal = inherited.GetValueOrDefault(fingerprint);
                issue = new Issue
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
                if (issue.Status != IssueStatus.Open)
                {
                    triaged.Add(fingerprint);
                }

                db.Issues.Add(issue);
            }

            issue.LastSeenAnalysisId = analysisId;
        }

        var gone = issues.Values.Where(i => i.Status == IssueStatus.Open && !current.ContainsKey(i.Fingerprint)).ToList();
        if (gone.Count > 0 && !exclusions.IsEmpty)
        {
            var goneAnalyses = gone.Select(i => i.LastSeenAnalysisId).Distinct().ToArray();
            var goneFingerprints = gone.Select(i => i.Fingerprint).ToArray();
            var excludedFingerprints = (await db.Findings
                    .AsNoTracking()
                    .Where(f => goneAnalyses.Contains(f.AnalysisId) && goneFingerprints.Contains(f.Fingerprint))
                    .Select(f => new { f.Fingerprint, f.FilePath })
                    .Distinct()
                    .ToListAsync(ct))
                .Where(f => exclusions.IsExcluded(f.FilePath))
                .Select(f => f.Fingerprint)
                .ToHashSet(StringComparer.Ordinal);
            gone = gone.Where(i => !excludedFingerprints.Contains(i.Fingerprint)).ToList();
        }

        foreach (var issue in gone)
        {
            issue.Status = IssueStatus.Fixed;
            issue.FixedInAnalysisId = analysisId;
        }

        return triaged;
    }

    private async Task<Dictionary<string, Issue>> DismissalsElsewhereAsync(
        Guid projectId, Guid branchId, string[] fingerprints, CancellationToken ct)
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

    private static bool IsScaEnabled(RuleStates serverStates, RuleStates projectStates)
    {
        if (projectStates.TryGetValue(RuleCatalog.VulnerableDependencyId, out var projectState))
        {
            return projectState == RuleState.Enabled;
        }

        if (serverStates.TryGetValue(RuleCatalog.VulnerableDependencyId, out var serverState))
        {
            return serverState == RuleState.Enabled;
        }

        return true;
    }

    private static string Truncate(string message) =>
        message.Length <= MaxMessageLength ? message : message[..(MaxMessageLength - 1)] + "…";

    [LoggerMessage(Level = LogLevel.Information, Message = "Project '{Project}' ({Ecosystem}) updated with {Count} new advisories in analysis {AnalysisId}")]
    private static partial void LogProjectUpdated(ILogger logger, string project, Ecosystem ecosystem, int count, Guid analysisId);
}
