using System.Text.Json;
using Lydius.Analyzers.Sca.Matching;
using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Advisories;

/// <summary>Matches package versions against the synced advisories.</summary>
internal sealed class AdvisoryQueryService(LydiusDbContext db)
{
    public async Task<IReadOnlyList<AdvisoryMatch>> QueryAsync(IReadOnlyList<PackageVersion> packages, CancellationToken ct)
    {
        var matches = new List<AdvisoryMatch>();

        foreach (var byEcosystem in packages.GroupBy(p => p.Ecosystem))
        {
            var ecosystem = byEcosystem.Key;
            var names = byEcosystem.Select(p => ecosystem.NormalizePackageName(p.Name)).Distinct().ToList();

            // Narrow by name in SQL; version ranges are evaluated in code.
            var candidates = (await db.AdvisoryPackages
                    .AsNoTracking()
                    .Where(p => p.Ecosystem == ecosystem && names.Contains(p.Name) && p.Advisory!.Withdrawn == null)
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

            foreach (var package in byEcosystem.Distinct())
            {
                var hits = candidates[ecosystem.NormalizePackageName(package.Name)]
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
        }

        return matches;
    }
}
