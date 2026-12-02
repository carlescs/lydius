using Lydius.Core.Dependencies;

namespace Lydius.Data.Entities;

/// <summary>One OSV "affected" entry: a package and the versions of it an advisory applies to.</summary>
public sealed class AdvisoryPackage
{
    public long Id { get; set; }

    public required string AdvisoryId { get; set; }

    public Advisory? Advisory { get; set; }

    public Ecosystem Ecosystem { get; set; }

    /// <summary>Normalized (lowercase) package name; see <see cref="EcosystemExtensions.NormalizePackageName"/>.</summary>
    public required string Name { get; set; }

    /// <summary>The OSV "affected" object as JSON (ranges, versions). Evaluated in code, not in SQL.</summary>
    public required string AffectedJson { get; set; }
}
