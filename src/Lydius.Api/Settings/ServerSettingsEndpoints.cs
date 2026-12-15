using Lydius.Api.Auth;
using Lydius.Api.Live;
using Lydius.Api.Rules;
using Lydius.Core.Contracts;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Settings;

/// <summary>Settings admins change in the dashboard (Settings → Server, Settings → Quality gate and the severities of Settings → Rules).</summary>
internal static class ServerSettingsEndpoints
{
    public sealed record ServerSettingsResponse(
        bool McpEnabled,
        bool PasskeysEnabled,
        int ActiveBranchWindowDays,
        int AnalysisRetentionDays,
        QualityGatePolicy QualityGate,
        SeverityOverrides SeverityOverrides,
        IReadOnlyList<BranchRetentionRule> BranchRetentionRules,
        RuleStates RuleStates);

    /// <summary>
    /// Fields left out (null) keep their value. <c>SeverityOverrides</c> replaces the server-wide severity overrides
    /// (rule id → severity; ADR 0048): a rule left out goes back to its own severity. <c>RuleStates</c> replaces the rules
    /// turned on or off for every project (rule id → Enabled or Disabled; ADR 0069): a rule left out goes back to its
    /// plugin's default, and a state equal to that default is not stored. <c>BranchRetentionRules</c> replaces
    /// the rules that remove inactive branches (ADR 0061); an empty list removes none.
    /// </summary>
    public sealed record UpdateServerSettingsRequest(
        bool? McpEnabled = null,
        bool? PasskeysEnabled = null,
        int? ActiveBranchWindowDays = null,
        int? AnalysisRetentionDays = null,
        QualityGatePolicy? QualityGate = null,
        SeverityOverrides? SeverityOverrides = null,
        IReadOnlyList<BranchRetentionRule>? BranchRetentionRules = null,
        RuleStates? RuleStates = null);

    public static RouteGroupBuilder MapServerSettingsEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/settings", async (LydiusDbContext db, CancellationToken ct) =>
        {
            var settings = await ServerSettingsStore.GetAsync(db, ct);
            return new ServerSettingsResponse(
                settings.McpEnabled,
                settings.PasskeysEnabled,
                settings.ActiveBranchWindowDays,
                settings.AnalysisRetentionDays,
                settings.QualityGate,
                settings.SeverityOverrides,
                settings.BranchRetentionRules,
                settings.RuleStates);
        });

        admin.MapPatch("/settings", UpdateSettingsAsync);

        return admin;
    }

    private static async Task<IResult> UpdateSettingsAsync(
        UpdateServerSettingsRequest request, LydiusDbContext db, IRuleRegistry rules, LiveUpdates live, CancellationToken ct)
    {
        if (Validate(request) is { } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.ServerSettings.SingleOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new ServerSettings();
            db.ServerSettings.Add(settings);
        }

        if (request.SeverityOverrides is not null)
        {
            var (overrides, overrideErrors) = RuleSettingsValidator.ValidateSeverityOverrides(
                rules, request.SeverityOverrides, settings.SeverityOverrides, dropDefaults: true);
            if (overrideErrors is not null)
            {
                return Results.ValidationProblem(overrideErrors);
            }

            settings.SeverityOverrides = overrides!;
        }

        if (request.RuleStates is not null)
        {
            var (states, stateErrors) = RuleSettingsValidator.ValidateRuleStates(rules, request.RuleStates, settings.RuleStates, dropDefaults: true);
            if (stateErrors is not null)
            {
                return Results.ValidationProblem(stateErrors);
            }

            settings.RuleStates = states!;
        }

        if (request.McpEnabled is { } mcpEnabled)
        {
            settings.McpEnabled = mcpEnabled;
        }

        if (request.PasskeysEnabled is { } passkeysEnabled)
        {
            settings.PasskeysEnabled = passkeysEnabled;
        }

        if (request.ActiveBranchWindowDays is { } windowDays)
        {
            settings.ActiveBranchWindowDays = windowDays;
        }

        if (request.AnalysisRetentionDays is { } analysisRetentionDays)
        {
            settings.AnalysisRetentionDays = analysisRetentionDays;
        }

        if (request.QualityGate is { } qualityGate)
        {
            settings.QualityGate = QualityGatePolicyValidator.Normalize(qualityGate);
        }

        if (request.BranchRetentionRules is { } branchRetentionRules)
        {
            settings.BranchRetentionRules = BranchRetention.Normalize(branchRetentionRules);
        }

        await db.SaveChangesAsync(ct);
        await live.PublishAsync(LiveUpdates.SettingsKind);
        return Results.Ok(new ServerSettingsResponse(
            settings.McpEnabled,
            settings.PasskeysEnabled,
            settings.ActiveBranchWindowDays,
            settings.AnalysisRetentionDays,
            settings.QualityGate,
            settings.SeverityOverrides,
            settings.BranchRetentionRules,
            settings.RuleStates));
    }

    /// <summary>Checks the fields of <paramref name="request"/> that need no stored state; null when they are valid.</summary>
    private static Dictionary<string, string[]>? Validate(UpdateServerSettingsRequest request)
    {
        if (request.ActiveBranchWindowDays is { } days && !BranchWindowLimits.IsValid(days))
        {
            return new Dictionary<string, string[]>
            {
                ["activeBranchWindowDays"] = [$"Must be between {BranchWindowLimits.MinimumDays} and {BranchWindowLimits.MaximumDays} days (0 shows all)."],
            };
        }

        if (request.AnalysisRetentionDays is { } retention && !RetentionLimits.IsValid(retention))
        {
            return new Dictionary<string, string[]>
            {
                ["analysisRetentionDays"] = [$"Must be between {RetentionLimits.MinimumDays} and {RetentionLimits.MaximumDays} days (0 keeps all)."],
            };
        }

        if (request.QualityGate is not null && QualityGatePolicyValidator.Validate(request.QualityGate) is { } gateErrors)
        {
            return gateErrors;
        }

        if (request.BranchRetentionRules is not null
            && BranchRetention.Validate(request.BranchRetentionRules, "branchRetentionRules") is { } retentionErrors)
        {
            return retentionErrors;
        }

        return null;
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
