using Lydius.Api.Auth;
using Lydius.Core.Contracts;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Settings;

/// <summary>Settings admins change in the dashboard (Settings → Server).</summary>
internal static class ServerSettingsEndpoints
{
    public sealed record ServerSettingsResponse(bool McpEnabled, int ActiveBranchWindowDays);

    /// <summary>Fields left out (null) keep their value.</summary>
    public sealed record UpdateServerSettingsRequest(bool? McpEnabled = null, int? ActiveBranchWindowDays = null);

    public static RouteGroupBuilder MapServerSettingsEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/settings", async (LydiusDbContext db, CancellationToken ct) =>
        {
            var settings = await ServerSettingsStore.GetAsync(db, ct);
            return new ServerSettingsResponse(settings.McpEnabled, settings.ActiveBranchWindowDays);
        });

        admin.MapPatch("/settings", async (UpdateServerSettingsRequest request, LydiusDbContext db, CancellationToken ct) =>
        {
            if (request.ActiveBranchWindowDays is { } days && !BranchWindowLimits.IsValid(days))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["activeBranchWindowDays"] = [$"Must be between {BranchWindowLimits.MinimumDays} and {BranchWindowLimits.MaximumDays} days (0 shows all)."],
                });
            }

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

            if (request.ActiveBranchWindowDays is { } windowDays)
            {
                settings.ActiveBranchWindowDays = windowDays;
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new ServerSettingsResponse(settings.McpEnabled, settings.ActiveBranchWindowDays));
        });

        return admin;
    }
}

/// <summary>Reads <see cref="ServerSettings"/>; a missing row means the defaults.</summary>
internal static class ServerSettingsStore
{
    public static async Task<ServerSettings> GetAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings.AsNoTracking().SingleOrDefaultAsync(s => s.Id == ServerSettings.SingletonId, ct)
        ?? new ServerSettings();

    public static async Task<bool> McpEnabledAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings.AsNoTracking().Where(s => s.Id == ServerSettings.SingletonId).Select(s => s.McpEnabled).SingleOrDefaultAsync(ct);

    public static async Task<int> ActiveBranchWindowDaysAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings
            .AsNoTracking()
            .Where(s => s.Id == ServerSettings.SingletonId)
            .Select(s => (int?)s.ActiveBranchWindowDays)
            .SingleOrDefaultAsync(ct)
        ?? BranchWindowLimits.DefaultDays;
}
