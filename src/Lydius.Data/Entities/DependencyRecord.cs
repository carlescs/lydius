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
}
