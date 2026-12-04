using Lydius.Api.Auth;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Settings;

/// <summary>Settings admins change in the dashboard (Settings → Server).</summary>
internal static class ServerSettingsEndpoints
{
    public sealed record ServerSettingsResponse(bool McpEnabled);

    /// <summary>Fields left out (null) keep their value.</summary>
    public sealed record UpdateServerSettingsRequest(bool? McpEnabled);

    public static RouteGroupBuilder MapServerSettingsEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/settings", async (LydiusDbContext db, CancellationToken ct) =>
            new ServerSettingsResponse(await ServerSettingsStore.McpEnabledAsync(db, ct)));

        admin.MapPatch("/settings", async (UpdateServerSettingsRequest request, LydiusDbContext db, CancellationToken ct) =>
        {
            var settings = await db.ServerSettings.SingleOrDefaultAsync(ct);
            if (settings is null)
            {
                settings = new ServerSettings();
                db.ServerSettings.Add(settings);
            }

            if (request.McpEnabled is { } mcpEnabled)
            {
                settings.McpEnabled = mcpEnabled;
            }

            await db.SaveChangesAsync(ct);
            return new ServerSettingsResponse(settings.McpEnabled);
        });

        return admin;
    }
}

/// <summary>Reads <see cref="ServerSettings"/>; a missing row means the defaults.</summary>
internal static class ServerSettingsStore
{
    public static async Task<bool> McpEnabledAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings.AsNoTracking().Where(s => s.Id == ServerSettings.SingletonId).Select(s => s.McpEnabled).SingleOrDefaultAsync(ct);
}
