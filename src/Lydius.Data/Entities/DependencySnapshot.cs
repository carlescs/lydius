namespace Lydius.Data.Entities;

/// <summary>Content-addressed dependency snapshot shared across analyses whose dependencies did not change.</summary>
public sealed class DependencySnapshot
{
    public long Id { get; set; }

    /// <summary>Lowercase SHA-256 hex digest of the canonical <see cref="DependenciesJson"/> payload.</summary>
    public required string Hash { get; set; }

    /// <summary>Canonical JSON array of dependencies for an analysis.</summary>
    public required string DependenciesJson { get; set; }

    /// <summary>The key one dependency uses to refer to another in <c>DependsOn</c>.</summary>
    public static string Key(string name, string version) => $"{name}@{version}";
}
