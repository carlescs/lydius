using Lydius.Core.Dependencies;
using NuGet.Versioning;

namespace Lydius.Analyzers.Sca.Matching;

/// <summary>Parses and orders versions the way an ecosystem does.</summary>
internal static class VersionScheme
{
    /// <summary>
    /// npm: strict SemVer 2.0 (an optional leading "v" or "=" is tolerated, as npm does).
    /// NuGet: NuGet versions (1 to 4 numeric parts, case-insensitive pre-release labels).
    /// Maven: any version without spaces or range brackets, ordered as Maven orders it (<see cref="MavenVersion"/>).
    /// Build metadata never affects ordering.
    /// </summary>
    public static bool TryParse(Ecosystem ecosystem, string? value, out EcosystemVersion version)
    {
        version = null!;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();
        switch (ecosystem)
        {
            case Ecosystem.Npm:
                text = text.TrimStart('v', 'V', '=');
                if (SemanticVersion.TryParse(text, out var semVer))
                {
                    version = new EcosystemVersion(semVer);
                    return true;
                }

                return false;

            case Ecosystem.NuGet:
                if (NuGetVersion.TryParse(text, out var nuGetVersion))
                {
                    version = new EcosystemVersion(nuGetVersion);
                    return true;
                }

                return false;

            case Ecosystem.Maven:
                if (MavenVersion.TryParse(text, out var mavenVersion))
                {
                    version = new EcosystemVersion(mavenVersion);
                    return true;
                }

                return false;

            default:
                return false;
        }
    }

    public static int Compare(EcosystemVersion x, EcosystemVersion y) => x.CompareTo(y);
}
