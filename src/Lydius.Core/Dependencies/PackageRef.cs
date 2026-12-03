namespace Lydius.Core.Dependencies;

/// <summary>A package in a dependency path.</summary>
/// <param name="Name">Package name as written in the lockfile.</param>
/// <param name="Version">Resolved version; null for a local project (a NuGet project reference).</param>
public sealed record PackageRef(string Name, string? Version)
{
    /// <summary>Most dependency paths kept per finding.</summary>
    public const int MaxPathsPerFinding = 10;

    /// <summary>Most packages in one dependency path.</summary>
    public const int MaxPathLength = 100;

    public override string ToString() => Version is null ? Name : $"{Name}@{Version}";
}
