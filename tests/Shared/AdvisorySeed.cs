using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using Lydius.Data;
using Lydius.Data.Entities;

namespace Lydius.Testing;

/// <summary>Loads the OSV fixtures in tests/fixtures/osv into the advisory tables, as the worker would.</summary>
internal static class AdvisorySeed
{
    public static async Task SeedFixturesAsync(LydiusDbContext db, params string[] withdrawnIds)
    {
        foreach (var file in Directory.EnumerateFiles(TestPaths.Fixture("osv"), "*.json"))
        {
            var osv = OsvJson.Deserialize(await File.ReadAllTextAsync(file));
            var isWithdrawn = withdrawnIds.Contains(osv.Id);
            var packages = new List<AdvisoryPackage>();
            if (!isWithdrawn)
            {
                foreach (var affected in osv.Affected)
                {
                    if (affected.Package is not null && EcosystemExtensions.TryParseOsvName(affected.Package.Ecosystem, out var ecosystem))
                    {
                        packages.Add(new AdvisoryPackage
                        {
                            AdvisoryId = osv.Id,
                            Ecosystem = ecosystem,
                            Name = ecosystem.NormalizePackageName(affected.Package.Name),
                            AffectedJson = OsvJson.SerializeAffectedForStorage(affected),
                        });
                    }
                }
            }

            db.Advisories.Add(new Advisory
            {
                Id = osv.Id,
                Summary = osv.Summary,
                Severity = AdvisorySeverity.FromOsv(osv),
                Aliases = [.. osv.Aliases],
                Modified = osv.Modified,
                Withdrawn = isWithdrawn ? DateTimeOffset.UtcNow : null,
                Packages = packages,
            });
        }

        await db.SaveChangesAsync();
    }
}
