using Lydius.Analyzers.Sca;
using Lydius.Analyzers.Sca.Matching;
using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;

namespace Lydius.Testing;

/// <summary>Advisory source backed by OSV documents in memory, matching the same way the API does.</summary>
internal sealed class InMemoryAdvisorySource(IEnumerable<OsvAdvisory> advisories) : IAdvisorySource
{
    private readonly List<OsvAdvisory> advisories = [.. advisories];

    public List<IReadOnlyList<PackageVersion>> Queries { get; } = [];

    public static InMemoryAdvisorySource FromFixtures() =>
        new(Directory.EnumerateFiles(TestPaths.Fixture("osv"), "*.json").Select(f => OsvJson.Deserialize(File.ReadAllText(f))));

    public Task<IReadOnlyList<AdvisoryMatch>> QueryAsync(IReadOnlyList<PackageVersion> packages, CancellationToken ct)
    {
        Queries.Add(packages);
        var matches = new List<AdvisoryMatch>();
        foreach (var package in packages)
        {
            foreach (var advisory in advisories.Where(a => a.Withdrawn is null))
            {
                var fixedVersions = new List<string>();
                var affected = false;
                foreach (var entry in advisory.Affected)
                {
                    if (entry.Package is null
                        || !EcosystemExtensions.TryParseOsvName(entry.Package.Ecosystem, out var ecosystem)
                        || ecosystem != package.Ecosystem
                        || ecosystem.NormalizePackageName(entry.Package.Name) != ecosystem.NormalizePackageName(package.Name))
                    {
                        continue;
                    }

                    var result = AffectedVersionMatcher.Evaluate(ecosystem, entry, package.Version);
                    affected |= result.IsAffected;
                    fixedVersions.AddRange(result.FixedVersions);
                }

                if (affected)
                {
                    matches.Add(new AdvisoryMatch(
                        package, advisory.Id, advisory.Summary, AdvisorySeverity.FromOsv(advisory), advisory.Aliases, AffectedVersionMatcher.OrderVersions(package.Ecosystem, fixedVersions)));
                }
            }
        }

        return Task.FromResult<IReadOnlyList<AdvisoryMatch>>(matches);
    }
}
