using Lydius.Core.Analysis;
using Lydius.Core.Rules;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Data;

namespace Lydius.Api.Dashboard;

// Read models for the dashboard. They are API-only (the CLI never sees them).

/// <summary>Fixed and dismissed counts for one finding category.</summary>
public sealed record CategoryCounts(int Fixed, int Dismissed);

/// <summary>Per-category fixed and dismissed counts for an analysis.</summary>
public sealed record CategoryBreakdown(
    CategoryCounts Code,
    CategoryCounts CodeSmells,
    CategoryCounts Hotspots,
    CategoryCounts Advisories);

/// <param name="MergeRequestId">The merge (pull) request the scan was for; null for branch scans.</param>
/// <param name="TargetBranch">That request's target branch.</param>
/// <param name="NewIssues">New issues, not counting dismissed ones (ADR 0033).</param>
/// <param name="ExistingIssues">Issues also in the baseline, not counting dismissed ones.</param>
/// <param name="DismissedIssues">Issues the analysis reports that are dismissed as false positive or won't fix.</param>
/// <param name="MergeRequestTitle">The merge (pull) request's title, when sent by the CLI.</param>
/// <param name="MergeRequestUrl">The merge (pull) request's web URL, when sent by the CLI.</param>
/// <param name="Coverage">The scan's coverage counts; null when it uploaded no coverage (ADR 0051).</param>
/// <param name="AdvisoryNewIssues">Of <paramref name="NewIssues"/>, the dependency advisories (ADR 0057).</param>
/// <param name="AdvisoryExistingIssues">Of <paramref name="ExistingIssues"/>, the dependency advisories.</param>
/// <param name="GateFailures">The issue conditions of the quality gate it failed; their issues are its blocking issues (ADR 0070).</param>
/// <param name="HotspotNewIssues">Of <paramref name="NewIssues"/>, the security hotspots.</param>
/// <param name="HotspotExistingIssues">Of <paramref name="ExistingIssues"/>, the security hotspots.</param>
/// <param name="CodeSmellNewIssues">Of <paramref name="NewIssues"/>, the code smells.</param>
/// <param name="CodeSmellExistingIssues">Of <paramref name="ExistingIssues"/>, the code smells.</param>
/// <param name="Breakdown">Per-category fixed and dismissed counts, populated on detail endpoints.</param>
public sealed record AnalysisSummary(
    Guid Id,
    Guid BranchId,
    string BranchName,
    string CommitSha,
    DateTimeOffset CreatedAt,
    GateStatus Gate,
    string GateReason,
    int NewIssues,
    int ExistingIssues,
    int FixedIssues,
    Guid? BaselineAnalysisId,
    string? MergeRequestId = null,
    string? TargetBranch = null,
    int DismissedIssues = 0,
    string? MergeRequestTitle = null,
    string? MergeRequestUrl = null,
    CoverageTotals? Coverage = null,
    int AdvisoryNewIssues = 0,
    int AdvisoryExistingIssues = 0,
    ArchitectureMetricsSummary? ArchitectureMetrics = null,
    IReadOnlyList<GateFailure>? GateFailures = null,
    int HotspotNewIssues = 0,
    int HotspotExistingIssues = 0,
    int CodeSmellNewIssues = 0,
    int CodeSmellExistingIssues = 0,
    CategoryBreakdown? Breakdown = null)
{
    /// <summary>Code issues (everything but dependency advisories, security hotspots and code smells) that are new.</summary>
    public int CodeNewIssues => NewIssues - AdvisoryNewIssues - HotspotNewIssues - CodeSmellNewIssues;

    /// <summary>Code issues that are also in the baseline.</summary>
    public int CodeExistingIssues => ExistingIssues - AdvisoryExistingIssues - HotspotExistingIssues - CodeSmellExistingIssues;

    /// <summary>Columns projected from <c>Analysis</c> for <see cref="CoverageOf"/>.</summary>
    public readonly record struct CoverageColumns
    {
        public int? Lines { get; init; }
        public int? Covered { get; init; }
        public int? Branches { get; init; }
        public int? CoveredBranches { get; init; }
        public int? NewLines { get; init; }
        public int? NewCovered { get; init; }
        public int? NewBranches { get; init; }
        public int? NewCoveredBranches { get; init; }
    }

    /// <summary>Columns projected from <c>Analysis</c> for <see cref="ArchitectureOf"/>.</summary>
    public readonly record struct ArchitectureColumns
    {
        public int? Modules { get; init; }
        public int? Types { get; init; }
        public double? AvgInstability { get; init; }
        public double? AvgDistance { get; init; }
        public double? MaxDistance { get; init; }
        public int? MaxCoupling { get; init; }
        public int? MaxLcom4 { get; init; }
        public int? LowCohesionTypes { get; init; }
    }

    /// <summary>
    /// The coverage totals stored on an analysis; null when it uploaded none (ADR 0051). Called in query projections,
    /// where EF Core runs it on the selected columns.
    /// </summary>
    public static CoverageTotals? CoverageOf(CoverageColumns c) =>
        c.Lines is { } coverable
            ? new CoverageTotals(coverable, c.Covered ?? 0, c.Branches ?? 0, c.CoveredBranches ?? 0, c.NewLines, c.NewCovered, c.NewBranches, c.NewCoveredBranches)
            : null;

    public static ArchitectureMetricsSummary? ArchitectureOf(ArchitectureColumns c) =>
        c.Modules is { } moduleCount
            ? new ArchitectureMetricsSummary(
                moduleCount,
                c.Types ?? 0,
                c.AvgInstability ?? 0.0,
                c.AvgDistance ?? 0.0,
                c.MaxDistance ?? 0.0,
                c.MaxCoupling ?? 0,
                c.MaxLcom4 ?? 0,
                c.LowCohesionTypes ?? 0)
            : null;
}

/// <summary>
/// One recent main-branch analysis of a project, for the projects list's gate strip and sparkline. The issue counts are
/// code issues only; <paramref name="AdvisoryIssues"/> counts the dependency advisories (ADR 0057),
/// <paramref name="HotspotIssues"/> counts the security hotspots and <paramref name="CodeSmellIssues"/> counts the code smells.
/// </summary>
public sealed record ProjectTrendPoint(
    Guid AnalysisId,
    DateTimeOffset CreatedAt,
    GateStatus Gate,
    int OpenIssues,
    int NewIssues,
    int FixedIssues,
    int AdvisoryIssues = 0,
    int HotspotIssues = 0,
    int CodeSmellIssues = 0);

/// <summary>A project in the projects list. <c>Severities</c> are code issues only; <c>AdvisorySeverities</c> are the dependency advisories (ADR 0057); <c>HotspotSeverities</c> are the security hotspots; <c>CodeSmellSeverities</c> are the code smells.</summary>
public sealed record ProjectSummary(
    Guid Id,
    string Name,
    string? RepoUrl,
    string MainBranch,
    DateTimeOffset CreatedAt,
    int BranchCount,
    AnalysisSummary? LatestMainAnalysis,
    int ActiveBranchCount = 0,
    IReadOnlyList<SeverityCount>? Severities = null,
    IReadOnlyList<KindCount>? Kinds = null,
    IReadOnlyList<ProjectTrendPoint>? MainTrend = null,
    int ActiveMergeRequestCount = 0,
    IReadOnlyList<SeverityCount>? AdvisorySeverities = null,
    IReadOnlyList<SeverityCount>? HotspotSeverities = null,
    IReadOnlyList<SeverityCount>? CodeSmellSeverities = null);

public sealed record BranchSummary(Guid Id, string Name, bool IsMain, int AnalysisCount, AnalysisSummary? LatestAnalysis);

public sealed record MergeRequestSummary(
    string Id,
    string SourceBranch,
    string TargetBranch,
    string? Title,
    string? Url,
    int AnalysisCount,
    AnalysisSummary LatestAnalysis);

public sealed record MergeRequestList(
    IReadOnlyList<MergeRequestSummary> Items,
    int TotalCount,
    int EffectiveWindowDays);

public sealed record ProjectDetail(
    Guid Id,
    string Name,
    string? RepoUrl,
    string MainBranch,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BranchSummary> Branches,
    RuleStates RuleStates,
    RuleSettings RuleSettings,
    int TotalBranchCount = 0,
    int? ActiveBranchWindowDays = null,
    int EffectiveBranchWindowDays = BranchWindowLimits.DefaultDays,
    int DefaultBranchWindowDays = BranchWindowLimits.DefaultDays,
    QualityGatePolicy? QualityGate = null,
    QualityGatePolicy? EffectiveQualityGate = null,
    QualityGatePolicy? DefaultQualityGate = null,
    SeverityOverrides? SeverityOverrides = null,
    SeverityOverrides? DefaultSeverityOverrides = null,
    IReadOnlyList<string>? AnalysisExclusions = null,
    IReadOnlyList<string>? CoverageExclusions = null,
    IReadOnlyList<BranchRetentionRule>? BranchRetentionRules = null,
    IReadOnlyList<BranchRetentionRule>? DefaultBranchRetentionRules = null,
    RuleStates? DefaultRuleStates = null);

public sealed record AnalysisDetail(
    AnalysisSummary Analysis,
    Guid ProjectId,
    string ProjectName,
    string? BaselineBranch,
    string? BaselineCommitSha);

/// <param name="Dismissal">Set when the finding's issue is dismissed as a false positive or won't fix (ADR 0032).</param>
/// <param name="AnalysisId">
/// Set when the finding belongs to another analysis than the one listed: a dismissed issue of the branch that the
/// listed analysis no longer reports, at the last analysis that did (ADR 0045).
/// </param>
public sealed record FindingItem(
    long Id,
    string Fingerprint,
    string RuleId,
    FindingKind Kind,
    Severity Severity,
    string FilePath,
    int? Line,
    string Message,
    string? HelpUri,
    bool IsNew,
    IssueDismissal? Dismissal = null,
    Guid? AnalysisId = null,
    string? RuleGroup = null,
    FindingRepeat? Repeat = null,
    bool IsSecurityHotspot = false,
    bool IsCodeSmell = false);

/// <summary>
/// Set on a finding when other findings of the same list have the same rule, severity and message (and, in the
/// default order, the same newness): the list keeps them together, and the dashboard shows them as one issue in
/// several places (ADR 0072).
/// </summary>
/// <param name="Key">Shared by the findings of the repeat; the same on every page of the list.</param>
/// <param name="Count">How many findings of the whole filtered list (or of the opened group) it holds.</param>
/// <param name="NewCount">How many of those are new in the listed analysis.</param>
public sealed record FindingRepeat(string Key, int Count, int NewCount);

/// <summary>One finding with the code around it, for its page in the dashboard.</summary>
/// <param name="EndLine">Last line when the finding spans several.</param>
/// <param name="Snippet">Null when the finding has no line or the CLI uploaded no code.</param>
/// <param name="DependencyPaths">
/// For a vulnerable dependency, how it gets into the project: paths from a direct dependency (or local
/// project) to the vulnerable package, shortest first. Empty for other findings and older CLIs.
/// </param>
/// <param name="Complexity">For complexity findings, how the score was calculated; null otherwise.</param>
public sealed record FindingDetail(
    FindingItem Finding,
    int? EndLine,
    CodeSnippet? Snippet,
    IReadOnlyList<IReadOnlyList<PackageRef>> DependencyPaths,
    AnalysisSummary Analysis,
    Guid ProjectId,
    string ProjectName,
    ComplexityBreakdown? Complexity = null);

/// <summary>
/// A finding of the baseline that an analysis fixed, with the code as it was and the code that fixed it (ADR 0041).
/// </summary>
/// <param name="Finding">The baseline's finding.</param>
/// <param name="Before">The code around the finding in the baseline; null when that scan uploaded none.</param>
/// <param name="After">What stands where that code was in the fixing analysis; null when its scan uploaded none or the file is gone.</param>
/// <param name="FixUploaded">The fixing scan uploaded where the code is now (or that the file is gone).</param>
/// <param name="FileRemoved">The finding's file no longer exists in the fixing analysis.</param>
/// <param name="Analysis">The fixing analysis.</param>
/// <param name="BaselineAnalysisId">The analysis the finding belongs to.</param>
public sealed record FixedFindingDetail(
    FindingItem Finding,
    int? EndLine,
    CodeSnippet? Before,
    CodeSnippet? After,
    bool FixUploaded,
    bool FileRemoved,
    AnalysisSummary Analysis,
    Guid BaselineAnalysisId,
    Guid ProjectId,
    string ProjectName);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record SeverityCount(Severity Severity, int Count);

public sealed record RuleCount(string RuleId, int Count, string? Group = null);

/// <summary>Counts over all of an analysis's findings, regardless of the current filter, to build filter controls.</summary>
/// <param name="Severities">Findings per severity, leaving out dismissed ones (ADR 0033); so do <paramref name="Rules"/> and <paramref name="NewCount"/>.</param>
/// <param name="Total">All findings, dismissed ones included.</param>
/// <param name="DismissedCount">Findings whose issue is dismissed as a false positive or won't fix (ADR 0032).</param>
public sealed record FindingFacets(IReadOnlyList<SeverityCount> Severities, IReadOnlyList<RuleCount> Rules, int NewCount, int Total, int DismissedCount);

/// <summary>One group of a grouped findings list: its findings are fetched with <c>group=</c> (ADR 0058).</summary>
public sealed record FindingGroup(string Key, string Label, int Count, Severity Worst, int NewCount);

/// <param name="GroupedBy">How the list is grouped (<c>ruleGroup</c>, <c>rule</c>, <c>file</c>, <c>severity</c>), or <c>none</c> when it is flat, which <c>groupBy=auto</c> decides by length.</param>
/// <param name="Groups">Set when the list is grouped (<c>groupBy=</c>) and no group is opened: the groups over the whole filtered list, and no items.</param>
public sealed record FindingsPage(IReadOnlyList<FindingItem> Items, int Total, int Page, int PageSize, FindingFacets Facets, IReadOnlyList<FindingGroup>? Groups = null, string? GroupedBy = null);

/// <summary>A finding next to another in a list, and the analysis it belongs to.</summary>
public sealed record FindingNeighbour(long Id, Guid AnalysisId);

/// <summary>A finding's place in a filtered list (ADR 0083).</summary>
/// <param name="Position">Its place, from 1; null when the list does not have it.</param>
public sealed record FindingNeighbours(int? Position, int Total, FindingNeighbour? Previous, FindingNeighbour? Next);

/// <summary>An advisory affecting a dependency: one SCA finding of the same analysis.</summary>
public sealed record DependencyAdvisory(string Id, Severity Severity, long FindingId);

/// <summary>One dependency of an analysis.</summary>
/// <param name="DependsOn">Ids of the dependencies (of the same lockfile) this one depends on.</param>
/// <param name="Advisories">Advisories that affect this package and version, most severe first.</param>
/// <param name="Description">Cached package description from its public registry, or null when unavailable.</param>
public sealed record DependencyItem(
    long Id,
    Ecosystem Ecosystem,
    string Name,
    string Version,
    bool IsDirect,
    string ManifestPath,
    IReadOnlyList<long> DependsOn,
    IReadOnlyList<DependencyAdvisory> Advisories,
    string? Description = null);

/// <summary>
/// <c>GET /api/analyses/{id}/dependencies</c>: all dependencies of an analysis, ordered by lockfile and name.
/// <paramref name="HasGraph"/> is false when the CLI uploaded no links between them (older CLIs), so no tree can be drawn.
/// </summary>
public sealed record DependencyList(IReadOnlyList<DependencyItem> Items, bool HasGraph, bool PendingMetadata = false);

public sealed record KindCount(FindingKind Kind, int Count);

/// <summary>A project on the home page: its latest main-branch analysis and that analysis's findings per severity.</summary>
public sealed record ProjectHealth(
    Guid Id,
    string Name,
    AnalysisSummary? LatestMainAnalysis,
    IReadOnlyList<SeverityCount> Severities,
    IReadOnlyList<SeverityCount>? AdvisorySeverities = null,
    IReadOnlyList<SeverityCount>? HotspotSeverities = null,
    IReadOnlyList<SeverityCount>? CodeSmellSeverities = null);

/// <summary>An analysis of any project and branch, for the home page's list of recent scans.</summary>
public sealed record RecentAnalysis(AnalysisSummary Analysis, Guid ProjectId, string ProjectName);

/// <summary>Which advisories <c>GET /api/vulnerabilities</c> lists.</summary>
public enum FeedScope
{
    /// <summary>Every synced advisory (the default).</summary>
    All,

    /// <summary>Only the advisories open on a project's latest main-branch analysis.</summary>
    Projects,
}

/// <summary>A project whose latest main-branch analysis has an advisory open.</summary>
/// <param name="Message">The finding's message: the package and version affected, and the fixed versions.</param>
/// <param name="IsNew">The latest scan reported it for the first time.</param>
/// <param name="FilePath">The lockfile or image that brings the package.</param>
/// <param name="Packages">The affected package, once per installed version.</param>
public sealed record AffectedProject(
    Guid ProjectId,
    string ProjectName,
    Guid AnalysisId,
    long FindingId,
    string Message,
    bool IsNew,
    string FilePath,
    IReadOnlyList<PackageRef> Packages);

/// <summary>An advisory of the home page's vulnerability feed.</summary>
/// <param name="AdvisoryId">OSV id, e.g. GHSA-xxxx-xxxx-xxxx.</param>
/// <param name="Published">When the advisory was published, or null when unknown.</param>
/// <param name="Affected">The projects it is open in; empty when none of them is affected.</param>
/// <param name="HelpUri">The page that explains the advisory.</param>
public sealed record VulnerabilityFeedItem(
    string AdvisoryId,
    string? Summary,
    Severity Severity,
    DateTimeOffset? Published,
    IReadOnlyList<AffectedProject> Affected,
    string? HelpUri = null);

/// <summary>One day (UTC) of the home page's charts.</summary>
/// <param name="OpenIssues">Findings of each project's latest main-branch analysis made by the end of the day, summed.</param>
/// <param name="PassedAnalyses">Analyses of any branch made that day whose gate passed.</param>
/// <param name="FailedAnalyses">Those whose gate failed.</param>
public sealed record OverviewDay(DateOnly Date, int OpenIssues, int PassedAnalyses, int FailedAnalyses, int OpenAdvisories = 0, int OpenHotspots = 0, int OpenCodeSmells = 0);

/// <summary>
/// <c>GET /api/overview?days=30</c>: every project's status, the findings open on main branches by severity and
/// kind, a day-by-day trend (oldest first, ending today) and the latest analyses.
/// </summary>
public sealed record Overview(
    int Days,
    IReadOnlyList<ProjectHealth> Projects,
    IReadOnlyList<SeverityCount> Severities,
    IReadOnlyList<KindCount> Kinds,
    IReadOnlyList<OverviewDay> Trend,
    IReadOnlyList<RecentAnalysis> RecentAnalyses,
    IReadOnlyList<SeverityCount>? AdvisorySeverities = null,
    IReadOnlyList<SeverityCount>? HotspotSeverities = null,
    IReadOnlyList<SeverityCount>? CodeSmellSeverities = null);

/// <summary>One analysis of <c>GET /api/branches/{id}/trend</c>, with its code issues (and, separately, its dependency advisories, security hotspots and code smells) per severity.</summary>
public sealed record TrendPoint(
    AnalysisSummary Analysis,
    IReadOnlyList<SeverityCount> Severities,
    IReadOnlyList<SeverityCount>? AdvisorySeverities = null,
    IReadOnlyList<SeverityCount>? HotspotSeverities = null,
    IReadOnlyList<SeverityCount>? CodeSmellSeverities = null);

/// <summary>One file of an analysis's coverage (ADR 0051).</summary>
/// <param name="NewCoverableLines">Coverable lines that changed since the baseline; 0 when none did or it is unknown.</param>
public sealed record CoverageFileItem(
    string Path,
    int CoverableLines,
    int CoveredLines,
    int Branches,
    int CoveredBranches,
    int NewCoverableLines,
    int NewCoveredLines)
{
    public double? LinePercent => CoverageTotals.Percent(CoveredLines, CoverableLines);

    public double? NewLinePercent => CoverageTotals.Percent(NewCoveredLines, NewCoverableLines);
}

/// <summary><c>GET /api/analyses/{id}/coverage</c>: the analysis's coverage and a page of its files.</summary>
/// <param name="Coverage">Null when the analysis uploaded no coverage; then there are no files.</param>
/// <param name="NewCodeKnown">Whether the scan told which lines changed since its baseline.</param>
public sealed record CoverageFilesPage(
    CoverageTotals? Coverage, bool NewCodeKnown, IReadOnlyList<CoverageFileItem> Items, int Total, int Page, int PageSize);

/// <summary><c>GET /api/analyses/{id}/coverage/file?path=</c>: one file's coverable lines.</summary>
/// <param name="Lines"><c>[line, hits]</c> or <c>[line, hits, branches, coveredBranches]</c>, sorted.</param>
/// <param name="ChangedLines">Coverable lines that changed since the baseline.</param>
/// <param name="Uncovered">Uncovered lines as ranges ("12–18, 40"), empty when all are covered.</param>
public sealed record CoverageFileDetail(CoverageFileItem File, IReadOnlyList<int[]> Lines, IReadOnlyList<int> ChangedLines, string Uncovered);

/// <summary><c>GET /api/analyses/{id}/architecture</c>: the analysis's coupling and cohesion metrics.</summary>
/// <param name="ModuleCycles">Modules that depend on each other, of the language asked for, whatever <c>q</c> matches (ADR 0071).</param>
/// <param name="TypeCycles">Types that depend on each other, likewise.</param>
/// <param name="Limits">The project's <c>high-coupling</c> and <c>low-cohesion</c> maximums, one entry per language.</param>
public sealed record ArchitectureMetricsResponse(
    ArchitectureMetricsSummary? Summary,
    IReadOnlyList<UploadedModuleMetrics> Modules,
    IReadOnlyList<UploadedTypeMetrics> Types,
    int TotalTypes,
    int Page,
    int PageSize,
    IReadOnlyList<DependencyCycle> ModuleCycles,
    IReadOnlyList<DependencyCycle> TypeCycles,
    IReadOnlyList<ArchitectureLimits> Limits);

/// <summary><c>GET /api/analyses/{id}/architecture/graph</c>: full module/type nodes and dependency edges for diagrams.</summary>
public sealed record ArchitectureGraphResponse(
    ArchitectureMetricsSummary? Summary,
    IReadOnlyList<UploadedModuleMetrics> Modules,
    IReadOnlyList<UploadedTypeMetrics> Types,
    IReadOnlyList<UploadedArchitectureEdge> ModuleEdges,
    IReadOnlyList<UploadedArchitectureEdge> TypeEdges,
    IReadOnlyList<DependencyCycle> ModuleCycles,
    IReadOnlyList<DependencyCycle> TypeCycles,
    IReadOnlyList<ArchitectureLimits> Limits);

/// <summary>
/// The maximums a language's types are held to: the <c>max</c> of the project's <c>{language}/high-coupling</c> and
/// <c>{language}/low-cohesion</c> rules, their defaults when the project sets none (ADR 0071). The dashboard colours
/// types by them whether or not the rules run.
/// </summary>
public sealed record ArchitectureLimits(string Language, int MaxCoupling, int MaxLcom4);
