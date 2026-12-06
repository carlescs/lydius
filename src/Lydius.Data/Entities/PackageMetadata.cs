using Lydius.Core.Dependencies;

namespace Lydius.Data.Entities;

/// <summary>Cached metadata for a package version fetched from its public registry (npm or NuGet).</summary>
public sealed class PackageMetadata
{
    public const int MaxDescriptionLength = 2000;

    public Ecosystem Ecosystem { get; set; }

    /// <summary>Normalized package name (<see cref="EcosystemExtensions.NormalizePackageName"/>).</summary>
    public required string Name { get; set; }

    /// <summary>Normalized version string (trimmed, lowercased).</summary>
    public required string Version { get; set; }

    /// <summary>Short package description from the registry; null when unavailable or not found.</summary>
    public string? Description { get; set; }

    public DateTimeOffset FetchedAt { get; set; }

    /// <summary>Set after transient errors so the worker retries later; null when resolved or permanently absent (404).</summary>
    public DateTimeOffset? RetryAt { get; set; }
}
