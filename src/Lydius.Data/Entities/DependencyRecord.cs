using Lydius.Core.Dependencies;

namespace Lydius.Data.Entities;

/// <summary>A dependency found by one analysis.</summary>
public sealed class DependencyRecord
{
    public long Id { get; set; }

    public Guid AnalysisId { get; set; }

    public Ecosystem Ecosystem { get; set; }

    public required string Name { get; set; }

    public required string Version { get; set; }

    public bool IsDirect { get; set; }

    public required string ManifestPath { get; set; }

    /// <summary>
    /// The packages this one depends on, as <c>name@version</c> keys of other dependencies of the same
    /// analysis and lockfile (see <see cref="Key"/>). Empty for packages with none, and for uploads from
    /// CLIs that did not send them.
    /// </summary>
    public List<string> DependsOn { get; set; } = [];

    /// <summary>The key one dependency uses to refer to another in <see cref="DependsOn"/>.</summary>
    public static string Key(string name, string version) => $"{name}@{version}";
}
