using Lydius.Core.Contracts;
using Lydius.Core.Rules;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

/// <summary>Reads <see cref="ServerSettings"/>; a missing row means the defaults.</summary>
public static class ServerSettingsStore
{
    public static async Task<ServerSettings> GetAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings.AsNoTracking().SingleOrDefaultAsync(s => s.Id == ServerSettings.SingletonId, ct)
        ?? new ServerSettings();

    public static async Task<bool> McpEnabledAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings.AsNoTracking().Where(s => s.Id == ServerSettings.SingletonId).Select(s => s.McpEnabled).SingleOrDefaultAsync(ct);

    /// <summary>Whether passkeys sign people in and may be added (ADR 0054). On when there is no row.</summary>
    public static async Task<bool> PasskeysEnabledAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings
            .AsNoTracking()
            .Where(s => s.Id == ServerSettings.SingletonId)
            .Select(s => (bool?)s.PasskeysEnabled)
            .SingleOrDefaultAsync(ct)
        ?? true;

    public static async Task<int> ActiveBranchWindowDaysAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings
            .AsNoTracking()
            .Where(s => s.Id == ServerSettings.SingletonId)
            .Select(s => (int?)s.ActiveBranchWindowDays)
            .SingleOrDefaultAsync(ct)
        ?? BranchWindowLimits.DefaultDays;

    public static async Task<QualityGatePolicy> QualityGateAsync(LydiusDbContext db, CancellationToken ct) =>
        (await GetAsync(db, ct)).QualityGate;

    /// <summary>The server-wide severity overrides (ADR 0048).</summary>
    public static async Task<SeverityOverrides> SeverityOverridesAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings
            .AsNoTracking()
            .Where(s => s.Id == ServerSettings.SingletonId)
            .Select(s => s.SeverityOverrides)
            .SingleOrDefaultAsync(ct)
        ?? [];

    /// <summary>The rules turned on or off for every project (ADR 0069); empty without a settings row.</summary>
    public static async Task<RuleStates> RuleStatesAsync(LydiusDbContext db, CancellationToken ct) =>
        await db.ServerSettings
            .AsNoTracking()
            .Where(s => s.Id == ServerSettings.SingletonId)
            .Select(s => s.RuleStates)
            .SingleOrDefaultAsync(ct)
        ?? [];
}
