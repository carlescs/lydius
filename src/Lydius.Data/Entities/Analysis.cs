using Lydius.Core.Contracts;

namespace Lydius.Data.Entities;

/// <summary>One scan of one commit on one branch.</summary>
public sealed class Analysis
{
    public Guid Id { get; set; }

    public Guid BranchId { get; set; }

    public Branch? Branch { get; set; }

    public required string CommitSha { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The analysis this one was compared with (the merge request's target branch; otherwise the same branch, or the main branch for a new branch).</summary>
    public Guid? BaselineAnalysisId { get; set; }

    /// <summary>The merge (pull) request number this scan was for, as text; null for branch scans.</summary>
    public string? MergeRequestId { get; set; }

    /// <summary>The merge request's target branch, which the analysis was compared with; null for branch scans.</summary>
    public string? TargetBranch { get; set; }

    /// <summary>The merge (pull) request's title on its code host, when provided by the CLI.</summary>
    public string? MergeRequestTitle { get; set; }

    /// <summary>The merge (pull) request's web URL on its code host, when provided by the CLI.</summary>
    public string? MergeRequestUrl { get; set; }

    public GateStatus GateStatus { get; set; }

    public required string GateReason { get; set; }

    /// <summary>The issue conditions of the quality gate that this analysis failed; empty when it passed (ADR 0070).</summary>
    public IReadOnlyList<GateFailure> GateFailures { get; set; } = [];

    /// <summary>New issues, not counting dismissed ones (ADR 0033).</summary>
    public int NewIssues { get; set; }

    /// <summary>Issues also in the baseline, not counting dismissed ones (ADR 0033).</summary>
    public int ExistingIssues { get; set; }

    /// <summary>Issues this analysis reports that are dismissed as false positive or won't fix; kept up to date when issues are dismissed or reopened (ADR 0033).</summary>
    public int DismissedIssues { get; set; }

    /// <summary>Of <see cref="NewIssues"/>, the ones that are dependency advisories (SCA findings).</summary>
    public int AdvisoryNewIssues { get; set; }

    /// <summary>Of <see cref="ExistingIssues"/>, the ones that are dependency advisories.</summary>
    public int AdvisoryExistingIssues { get; set; }

    /// <summary>Of <see cref="NewIssues"/>, the ones that are security hotspots; the rest (besides advisories and code smells) are code issues.</summary>
    public int HotspotNewIssues { get; set; }

    /// <summary>Of <see cref="ExistingIssues"/>, the ones that are security hotspots.</summary>
    public int HotspotExistingIssues { get; set; }

    /// <summary>Of <see cref="NewIssues"/>, the ones that are code smells.</summary>
    public int CodeSmellNewIssues { get; set; }

    /// <summary>Of <see cref="ExistingIssues"/>, the ones that are code smells.</summary>
    public int CodeSmellExistingIssues { get; set; }

    public int FixedIssues { get; set; }

    public long? DependencySnapshotId { get; set; }

    public DependencySnapshot? DependencySnapshot { get; set; }

    /// <summary>Coverable lines of the scan's coverage reports; null when it uploaded no coverage (ADR 0051).</summary>
    public int? CoverableLines { get; set; }

    public int? CoveredLines { get; set; }

    public int? CoverableBranches { get; set; }

    public int? CoveredBranches { get; set; }

    /// <summary>Coverable lines that changed since the baseline; null when unknown.</summary>
    public int? NewCoverableLines { get; set; }

    public int? NewCoveredLines { get; set; }

    public int? NewCoverableBranches { get; set; }

    public int? NewCoveredBranches { get; set; }

    /// <summary>The per-file, per-line coverage, a <see cref="ContentBlob"/> (JSON).</summary>
    public string? CoverageHash { get; set; }

    public ContentBlob? CoverageBlob { get; set; }

    /// <summary>Summary architecture metrics for quick display; null when the scan uploaded none.</summary>
    public int? ArchitectureModuleCount { get; set; }

    public int? ArchitectureTypeCount { get; set; }

    public double? ArchitectureAvgInstability { get; set; }

    public double? ArchitectureAvgDistance { get; set; }

    public double? ArchitectureMaxDistance { get; set; }

    public int? ArchitectureMaxCoupling { get; set; }

    public int? ArchitectureMaxLcom4 { get; set; }

    public int? ArchitectureLowCohesionTypes { get; set; }

    /// <summary>The per-module and per-type architecture metrics, a <see cref="ContentBlob"/> (JSON).</summary>
    public string? ArchitectureMetricsHash { get; set; }

    public ContentBlob? ArchitectureMetricsBlob { get; set; }

    public List<FindingRecord> Findings { get; set; } = [];
}
