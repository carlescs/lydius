using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Api.Dashboard;

// Read models for the advisory (CVE) pages of the dashboard. API-only, like the other dashboard models.

/// <summary>One advisory in the dashboard list: what it affects and how severe it is.</summary>
/// <param name="Id">OSV id, e.g. GHSA-xxxx-xxxx-xxxx.</param>
/// <param name="Aliases">Other ids for the same advisory, e.g. CVE ids.</param>
/// <param name="Affected">The projects it is open in, on their main branch; empty when none of them is affected.</param>
public sealed record AdvisoryListItem(
    string Id,
    string? Summary,
    Severity Severity,
    IReadOnlyList<string> Aliases,
    DateTimeOffset? Published,
    DateTimeOffset Modified,
    DateTimeOffset? Withdrawn,
    IReadOnlyList<AdvisoryPackageRef> Packages,
    IReadOnlyList<AffectedProject> Affected);

/// <summary>A package an advisory affects.</summary>
public sealed record AdvisoryPackageRef(Ecosystem Ecosystem, string Name);

/// <summary>Full detail of one advisory, with the affected version ranges of each package and the projects it is open in.</summary>
public sealed record AdvisoryDetail(
    string Id,
    string? Summary,
    Severity Severity,
    IReadOnlyList<string> Aliases,
    DateTimeOffset? Published,
    DateTimeOffset Modified,
    DateTimeOffset? Withdrawn,
    IReadOnlyList<AdvisoryPackageDetail> Packages,
    IReadOnlyList<AffectedProject> Affected);

/// <summary>One affected package with its affected version ranges, as stored from OSV.</summary>
public sealed record AdvisoryPackageDetail(
    Ecosystem Ecosystem,
    string Name,
    IReadOnlyList<AdvisoryRange> Ranges,
    IReadOnlyList<string> Versions);

/// <summary>One affected version range: the events that open and close it.</summary>
public sealed record AdvisoryRange(string Type, IReadOnlyList<AdvisoryRangeEvent> Events);

/// <summary>One event of an affected range; exactly one property is set.</summary>
public sealed record AdvisoryRangeEvent(string? Introduced, string? Fixed, string? LastAffected, string? Limit);
