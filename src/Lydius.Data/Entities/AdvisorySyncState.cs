using Lydius.Core.Dependencies;

namespace Lydius.Data.Entities;

/// <summary>How far the OSV sync has got for one ecosystem.</summary>
public sealed class AdvisorySyncState
{
    public Ecosystem Ecosystem { get; set; }

    /// <summary>Newest OSV "modified" timestamp stored. The next sync fetches what changed after it.</summary>
    public DateTimeOffset LastModified { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }
}
