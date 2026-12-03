namespace Lydius.Core.Dependencies;

/// <summary>A resolved package from a lockfile.</summary>
/// <param name="Ecosystem">Package ecosystem.</param>
/// <param name="Name">Package name as written in the lockfile.</param>
/// <param name="Version">Exact resolved version.</param>
/// <param name="IsDirect">True when the project references it directly, false when it is transitive.</param>
/// <param name="ManifestPath">Lockfile path relative to the workspace root, with forward slashes.</param>
public sealed record Dependency(Ecosystem Ecosystem, string Name, string Version, bool IsDirect, string ManifestPath)
{
    /// <summary>
    /// The packages this one depends on, resolved to the versions installed from the same lockfile,
    /// ordered by name. Each is itself a dependency of the same lockfile (local projects are left out).
    /// Empty when it has none.
    /// </summary>
    public IReadOnlyList<PackageRef> DependsOn { get; init; } = [];
}
