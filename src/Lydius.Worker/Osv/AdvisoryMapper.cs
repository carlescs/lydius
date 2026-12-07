using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using Lydius.Data.Entities;

namespace Lydius.Worker.Osv;

internal static class AdvisoryMapper
{
    /// <summary>
    /// Maps an OSV advisory to storage. All supported ecosystems' entries are kept, whichever export the
    /// advisory came from, so syncing NuGet and npm never overwrite each other's packages.
    /// </summary>
    public static Advisory ToEntity(OsvAdvisory osv)
    {
        var packages = new List<AdvisoryPackage>();
        if (osv.Withdrawn is null)
        {
            foreach (var affected in osv.Affected)
            {
                // Entries without a package (GIT ranges only) can't match a dependency, so they aren't stored.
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

        return new Advisory
        {
            Id = osv.Id,
            Summary = Truncate(osv.Summary ?? FirstLine(osv.Details), 1000),
            Severity = AdvisorySeverity.FromOsv(osv),
            Aliases = [.. osv.Aliases],
            Published = osv.Published?.ToUniversalTime(),
            Modified = osv.Modified.ToUniversalTime(),
            Withdrawn = osv.Withdrawn?.ToUniversalTime(),
            Packages = packages,
        };
    }

    private static string? FirstLine(string? text) =>
        text?.Split('\n', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    private static string? Truncate(string? text, int max) =>
        text is null || text.Length <= max ? text : text[..(max - 1)] + "…";
}
