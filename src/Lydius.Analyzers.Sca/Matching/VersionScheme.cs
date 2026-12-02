using Lydius.Core.Dependencies;
using NuGet.Versioning;

namespace Lydius.Analyzers.Sca.Matching;

/// <summary>Parses and orders versions the way an ecosystem does.</summary>
internal static class VersionScheme
{
    /// <summary>
    /// npm: strict SemVer 2.0 (an optional leading "v" or "=" is tolerated, as npm does).
    /// NuGet: NuGet versions (1 to 4 numeric parts, case-insensitive pre-release labels).
    /// Build metadata never affects ordering.
    /// </summary>
    public static bool TryParse(Ecosystem ecosystem, string? value, out SemanticVersion version)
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
                    version = semVer;
                    return true;
                }

                return false;

            case Ecosystem.NuGet:
                if (NuGetVersion.TryParse(text, out var nuGetVersion))
                {
                    version = nuGetVersion;
                    return true;
                }

                return false;

            default:
                return false;
        }
    }

    public static int Compare(SemanticVersion x, SemanticVersion y) => VersionComparer.VersionRelease.Compare(x, y);
}
