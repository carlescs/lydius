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

    private sealed record BranchTarget(Guid BranchId, Project Project, Guid LatestAnalysisId, long DependencySnapshotId);

    public Task<ProjectCheckResult> CheckIncrementalAsync(
        Ecosystem ecosystem, IReadOnlyCollection<string> changedAdvisoryIds, CancellationToken ct) =>
        changedAdvisoryIds.Count == 0
            ? Task.FromResult(ProjectCheckResult.Empty)
            : CheckCoreAsync(ecosystem, changedAdvisoryIds.ToArray(), ct);

    public Task<ProjectCheckResult> CheckFullAsync(Ecosystem ecosystem, CancellationToken ct) =>
        CheckCoreAsync(ecosystem, changedAdvisoryIds: null, ct);

    private async Task<ProjectCheckResult> CheckCoreAsync(
        Ecosystem ecosystem, string[]? changedAdvisoryIds, CancellationToken ct)
    {
        var serverStates = await ServerSettingsStore.RuleStatesAsync(db, ct);
        var serverGate = await ServerSettingsStore.QualityGateAsync(db, ct);

        var branches = await db.Branches
            .AsNoTracking()
            .Where(b => b.IsMain)
            .Select(b => new
            {
                b.Id,
                Project = b.Project!,
                Latest = db.Analyses
                    .Where(a => a.BranchId == b.Id)
                    .OrderByDescending(a => a.CreatedAt)
                    .ThenByDescending(a => a.Id)
                    .Select(a => new { a.Id, a.DependencySnapshotId })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        var targets = branches
            .Where(x => x.Latest?.DependencySnapshotId is not null && IsScaEnabled(serverStates, x.Project.RuleStates))
            .Select(x => new BranchTarget(x.Id, x.Project, x.Latest!.Id, x.Latest.DependencySnapshotId!.Value))
            .ToList();
        if (targets.Count == 0)
        {
            return ProjectCheckResult.Empty;
        }

        var snapshotIds = targets.Select(t => t.DependencySnapshotId).Distinct().ToList();
        var snapshots = await db.DependencySnapshots
            .AsNoTracking()
            .Where(s => snapshotIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.DependenciesJson, ct);

        var projectsUpdated = 0;
        var newAdvisories = 0;
        var createdIds = new List<Guid>();

        foreach (var target in targets)
        {
            if (!snapshots.TryGetValue(target.DependencySnapshotId, out var depsJson))
            {
                continue;
            }

            var created = await CheckBranchAsync(ecosystem, target, depsJson, changedAdvisoryIds, serverGate, ct);
            if (created is not null)
            {
                projectsUpdated++;
                newAdvisories += created.Value.NewAdvisoryCount;
                createdIds.Add(created.Value.AnalysisId);
                LogProjectUpdated(logger, target.Project.Name, ecosystem, created.Value.NewAdvisoryCount, created.Value.AnalysisId);
            }
        }

        return new ProjectCheckResult(projectsUpdated, newAdvisories, createdIds);
    }

    private async Task<(Guid AnalysisId, int NewAdvisoryCount)?> CheckBranchAsync(
        Ecosystem ecosystem,
        BranchTarget target,
        string depsJson,
        string[]? changedAdvisoryIds,
        QualityGatePolicy serverGate,
        CancellationToken ct)
    {
        var exclusions = new PathExclusions(target.Project.AnalysisExclusions);
        var ecoDeps = DependencySnapshotJson.Deserialize(depsJson)
            .Where(d => d.Ecosystem == ecosystem && !exclusions.IsExcluded(d.ManifestPath))
            .ToList();
        if (ecoDeps.Count == 0)
        {
            return null;
        }

        var ecoManifestPaths = ecoDeps.Select(d => d.ManifestPath).ToHashSet(StringComparer.Ordinal);
        var normalizedNames = ecoDeps
            .Select(d => ecosystem.NormalizePackageName(d.Name))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (changedAdvisoryIds is not null
            && !await HasRelevantChangesAsync(ecosystem, target.LatestAnalysisId, ecoManifestPaths, normalizedNames, changedAdvisoryIds, ct))
        {
            return null;
        }

        var newEcoFindings = await EvaluateFindingsAsync(ecosystem, ecoDeps, normalizedNames, ct);
        if (await FindingsMatchExistingAsync(target.LatestAnalysisId, ecoManifestPaths, newEcoFindings, ct))
        {
            return null;
        }

        var qualityGate = target.Project.QualityGate ?? serverGate;
        return await CreateSnapshotAsync(
            target.Project, target.BranchId, target.LatestAnalysisId, ecoManifestPaths, exclusions, newEcoFindings, qualityGate, ct);
    }

    private async Task<bool> HasRelevantChangesAsync(
        Ecosystem ecosystem,
        Guid latestAnalysisId,
        HashSet<string> ecoManifestPaths,
        List<string> normalizedNames,
        string[] changedAdvisoryIds,
        CancellationToken ct)
    {
        var hasPackageMatch = await db.AdvisoryPackages
            .AsNoTracking()
            .AnyAsync(p => p.Ecosystem == ecosystem && normalizedNames.Contains(p.Name) && changedAdvisoryIds.Contains(p.AdvisoryId), ct);
        if (hasPackageMatch)
        {
            return true;
        }

        return await db.Findings
            .AsNoTracking()
            .AnyAsync(f => f.AnalysisId == latestAnalysisId && f.Kind == FindingKind.Sca
                && ecoManifestPaths.Contains(f.FilePath) && changedAdvisoryIds.Contains(f.RuleId), ct);
    }

    private async Task<bool> FindingsMatchExistingAsync(
        Guid latestAnalysisId,
        HashSet<string> ecoManifestPaths,
        IReadOnlyList<Finding> newEcoFindings,
        CancellationToken ct)
    {
        var existing = await db.Findings
            .AsNoTracking()
            .Where(f => f.AnalysisId == latestAnalysisId && f.Kind == FindingKind.Sca && ecoManifestPaths.Contains(f.FilePath))
            .Select(f => new { f.Fingerprint, f.Severity, f.Message })
            .ToListAsync(ct);

        var existingSet = existing.Select(f => (f.Fingerprint, f.Severity, f.Message)).ToHashSet();
        var newSet = newEcoFindings.Select(f => (f.Fingerprint.Value.ToLowerInvariant(), f.Severity, Truncate(f.Message))).ToHashSet();
        return existingSet.SetEquals(newSet);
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

    private static Dictionary<string, DependencyGraph> BuildGraphs(List<SnapshotDependency> ecoDeps) =>
        ecoDeps
            .GroupBy(d => d.ManifestPath, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => BuildManifestGraph(g.ToList()), StringComparer.Ordinal);

    private static DependencyGraph BuildManifestGraph(List<SnapshotDependency> items)
    {
        var graph = new DependencyGraph();
        var byKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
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
            AddDependencyEdges(graph, nodeIds[i], items[i].DependsOn, byKey);
        }

        return graph;
    }

    private static void AddDependencyEdges(
        DependencyGraph graph, int parentId, IReadOnlyList<string>? dependsOn, Dictionary<string, List<int>> byKey)
    {
        if (dependsOn is not { Count: > 0 })
        {
            return;
        }

        foreach (var targetKey in dependsOn)
        {
            if (byKey.TryGetValue(targetKey, out var targets))
            {
                foreach (var targetId in targets)
                {
                    graph.AddEdge(parentId, targetId);
                }
            }
        }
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
        var findingRecords = BuildFindingRecords(carriedFindings, newEcoFindings, newFingerprints, blobsByHash);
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

        var dismissed = await IssueLifecycle.UpdateAsync(
            db, project.Id, branchId, analysis.Id, current.Keys.ToHashSet(StringComparer.Ordinal),
            gone => ExcludedGoneFingerprintsAsync(gone, exclusions, ct), ct);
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

    private static List<FindingRecord> BuildFindingRecords(
        List<FindingRecord> carriedFindings,
        IReadOnlyList<Finding> newEcoFindings,
        HashSet<string> newFingerprints,
        Dictionary<string, string> blobsByHash)
    {
        var records = new List<FindingRecord>(carriedFindings.Count + newEcoFindings.Count);
        foreach (var f in carriedFindings)
        {
            records.Add(new FindingRecord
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
            var pathsJson = DependencyPathsJson.Serialize(f.DependencyPaths);
            string? pathsHash = null;
            if (pathsJson is not null)
            {
                pathsHash = DependencySnapshotJson.Sha256Hex(pathsJson);
                blobsByHash.TryAdd(pathsHash, pathsJson);
            }

            records.Add(new FindingRecord
            {
                Fingerprint = fp,
                RuleId = f.RuleId,
                Kind = FindingKind.Sca,
                Severity = f.Severity,
                FilePath = f.Location.FilePath,
                DependencyPathsHash = pathsHash,
                Message = Truncate(f.Message),
                HelpUri = null,
                IsNew = newFingerprints.Contains(fp),
            });
        }

        return records;
    }

    private async Task<HashSet<string>> ExcludedGoneFingerprintsAsync(
        List<Issue> gone, PathExclusions exclusions, CancellationToken ct)
    {
        if (exclusions.IsEmpty || gone.Count == 0)
        {
            return [];
        }

        var goneAnalyses = gone.Select(i => i.LastSeenAnalysisId).Distinct().ToArray();
        var goneFingerprints = gone.Select(i => i.Fingerprint).ToArray();
        return (await db.Findings
                .AsNoTracking()
                .Where(f => goneAnalyses.Contains(f.AnalysisId) && goneFingerprints.Contains(f.Fingerprint))
                .Select(f => new { f.Fingerprint, f.FilePath })
                .Distinct()
                .ToListAsync(ct))
            .Where(f => exclusions.IsExcluded(f.FilePath))
            .Select(f => f.Fingerprint)
            .ToHashSet(StringComparer.Ordinal);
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
