using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Core.Contracts;

/// <summary>A package version to look up. Body item of <c>POST /api/advisories/query</c>.</summary>
public sealed record PackageVersion(Ecosystem Ecosystem, string Name, string Version);

/// <summary>Body of <c>POST /api/advisories/query</c>.</summary>
public sealed record AdvisoryQueryRequest(IReadOnlyList<PackageVersion> Packages)
{
    /// <summary>Largest number of packages accepted in one request; clients batch above this.</summary>
    public const int MaxPackages = 2000;
}

/// <summary>One advisory affecting one queried package version.</summary>
/// <param name="Package">The queried package, echoed back as sent.</param>
/// <param name="AdvisoryId">OSV id, e.g. GHSA-xxxx-xxxx-xxxx.</param>
/// <param name="Aliases">Other ids for the same advisory, e.g. CVE ids.</param>
/// <param name="FixedVersions">Versions that fix the affected range(s), lowest first. Empty when no fix exists.</param>
public sealed record AdvisoryMatch(
    PackageVersion Package,
    string AdvisoryId,
    string? Summary,
    Severity Severity,
    IReadOnlyList<string> Aliases,
    IReadOnlyList<string> FixedVersions);

/// <summary>Response of <c>POST /api/advisories/query</c>.</summary>
public sealed record AdvisoryQueryResponse(IReadOnlyList<AdvisoryMatch> Matches);
