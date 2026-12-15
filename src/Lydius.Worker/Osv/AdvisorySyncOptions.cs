using Lydius.Core.Dependencies;

namespace Lydius.Worker.Osv;

public sealed class AdvisorySyncOptions
{
    public const string SectionName = "AdvisorySync";

    /// <summary>OSV's public data bucket: per-ecosystem <c>all.zip</c>, <c>modified_id.csv</c> and <c>{id}.json</c>.</summary>
    public Uri BaseUrl { get; set; } = new("https://osv-vulnerabilities.storage.googleapis.com/");

    public IList<Ecosystem> Ecosystems { get; set; } = [Ecosystem.NuGet, Ecosystem.Npm, Ecosystem.Maven];

    /// <summary>Time between successful syncs.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Time before retrying after a failed sync.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>When more advisories than this changed since the last sync, download the full archive instead.</summary>
    public int FullSyncThreshold { get; set; } = 2000;

    /// <summary>Advisories written per database round trip.</summary>
    public int BatchSize { get; set; } = 500;

    /// <summary>Parallel downloads of individual advisories during an incremental sync.</summary>
    public int MaxParallelDownloads { get; set; } = 8;
}
