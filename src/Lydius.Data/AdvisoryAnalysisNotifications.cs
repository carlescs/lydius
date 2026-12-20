using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

/// <summary>
/// The PostgreSQL channel used to tell the API when the worker creates a new analysis snapshot on a project's main
/// branch after syncing advisories. The payload is the new analysis's id.
/// </summary>
public static class AdvisoryAnalysisNotifications
{
    public const string Channel = "lydius_analyses";

    /// <summary>Sends a <c>NOTIFY</c> on <see cref="Channel"/>. Call it after saving the analysis, so listeners read the committed row.</summary>
    public static async Task NotifyAdvisoryAnalysisAsync(this LydiusDbContext db, Guid analysisId, CancellationToken ct = default)
    {
        await db.Database.ExecuteSqlAsync($"SELECT pg_notify({Channel}, {analysisId.ToString("D")})", ct);
    }
}
