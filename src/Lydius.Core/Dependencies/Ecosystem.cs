using System.Text.Json.Serialization;

namespace Lydius.Core.Dependencies;

/// <summary>Package ecosystems Lydius understands. JSON names match OSV's ecosystem names.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Ecosystem>))]
public enum Ecosystem
{
    [JsonStringEnumMemberName("NuGet")]
    NuGet,

    [JsonStringEnumMemberName("npm")]
    Npm,

    /// <summary>Maven Central and other Maven repositories, also used by Gradle; packages are named <c>groupId:artifactId</c>.</summary>
    [JsonStringEnumMemberName("Maven")]
    Maven,
}

public static class EcosystemExtensions
{
    /// <summary>The ecosystem's name in OSV data and URLs.</summary>
    public static string ToOsvName(this Ecosystem ecosystem) => ecosystem switch
    {
        Ecosystem.NuGet => "NuGet",
        Ecosystem.Npm => "npm",
        Ecosystem.Maven => "Maven",
        _ => throw new ArgumentOutOfRangeException(nameof(ecosystem), ecosystem, null),
    };

    public static bool TryParseOsvName(string? name, out Ecosystem ecosystem)
    {
        switch (name)
        {
            case "NuGet":
                ecosystem = Ecosystem.NuGet;
                return true;
            case "npm":
                ecosystem = Ecosystem.Npm;
                return true;
            case "Maven":
                ecosystem = Ecosystem.Maven;
                return true;
            default:
                ecosystem = default;
                return false;
        }
    }

    /// <summary>
    /// Canonical form of a package name for lookups. NuGet ids are case-insensitive; npm names are
    /// lowercase by rule (a few legacy packages are not); Maven's <c>groupId:artifactId</c> are lowercase in practice,
    /// so all are compared lowercased.
    /// </summary>
    public static string NormalizePackageName(this Ecosystem ecosystem, string name) =>
        name.Trim().ToLowerInvariant();
}
