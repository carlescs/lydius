using Lydius.Core.Findings;

namespace Lydius.Data.Entities;

/// <summary>A security advisory synced from OSV.</summary>
public sealed class Advisory
{
    /// <summary>OSV id, e.g. GHSA-xxxx-xxxx-xxxx or MAL-2026-1.</summary>
    public required string Id { get; set; }

    public string? Summary { get; set; }

    public Severity Severity { get; set; }

    public List<string> Aliases { get; set; } = [];

    public DateTimeOffset? Published { get; set; }

    public DateTimeOffset Modified { get; set; }

    /// <summary>Set when OSV withdrew the advisory; withdrawn advisories never match.</summary>
    public DateTimeOffset? Withdrawn { get; set; }

    public List<AdvisoryPackage> Packages { get; set; } = [];
}
