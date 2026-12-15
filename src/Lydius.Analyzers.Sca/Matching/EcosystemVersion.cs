using NuGet.Versioning;

namespace Lydius.Analyzers.Sca.Matching;

/// <summary>A parsed package version, ordered by its ecosystem's rules (see <see cref="VersionScheme"/>).</summary>
internal sealed class EcosystemVersion : IComparable<EcosystemVersion>, IEquatable<EcosystemVersion>
{
    private readonly SemanticVersion? semantic;
    private readonly MavenVersion? maven;

    public EcosystemVersion(SemanticVersion version) => semantic = version;

    public EcosystemVersion(MavenVersion version) => maven = version;

    /// <summary>The version as shown to people: NuGet and npm normalize it (1.0 is 1.0.0); Maven versions keep their text.</summary>
    public string Display => semantic?.ToNormalizedString() ?? maven!.Text;

    public int CompareTo(EcosystemVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        if (semantic is not null && other.semantic is not null)
        {
            return VersionComparer.VersionRelease.Compare(semantic, other.semantic);
        }

        if (maven is not null && other.maven is not null)
        {
            return maven.CompareTo(other.maven);
        }

        throw new InvalidOperationException("Versions of different ecosystems cannot be compared.");
    }

    public bool Equals(EcosystemVersion? other) => other is not null && CompareTo(other) == 0;

    public override bool Equals(object? obj) => Equals(obj as EcosystemVersion);

    public override int GetHashCode() =>
        semantic is not null ? VersionComparer.VersionRelease.GetHashCode(semantic) : StringComparer.Ordinal.GetHashCode(maven!.Canonical);

    public override string ToString() => Display;
}
