using Lydius.Api.Auth;
using Lydius.Api.Live;
using Lydius.Api.Oidc;
using Lydius.Api.Rules;
using Lydius.Api.Settings;
using Lydius.Api.Users;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Endpoints;

/// <summary>Project and user management: the server admin key or a signed-in admin.</summary>
internal static class AdminEndpoints
{
    public sealed record CreateProjectRequest(string Name, string? RepoUrl, string? MainBranch);

    /// <summary>
    /// Fields left out (null) keep their value; an empty <c>RepoUrl</c> removes the repository link.
    /// <c>DisabledRules</c> replaces the list of rules that are off (catalog ids), rules off by default included: leaving one
    /// of those out turns it on (ADR 0069); an empty list turns every rule on.
    /// <c>RuleSettings</c> replaces the values of rule parameters (rule id → parameter → value), checked against the plugins'
    /// parameter definitions; values equal to a default are not stored (ADR 0040).
    /// <c>ActiveBranchWindowDays</c> overrides the global window (<c>0</c> shows all); <c>ClearActiveBranchWindowDays</c> resets to the global default.
    /// <c>QualityGate</c> overrides the global quality gate policy; <c>ClearQualityGate</c> resets to the global default.
    /// <c>SeverityOverrides</c> replaces the project's severity overrides (rule id → severity; ADR 0048): a rule left out
    /// inherits the server-wide override, or else its own severity.
    /// <c>AnalysisExclusions</c> and <c>CoverageExclusions</c> replace the project's glob patterns of paths left out of the
    /// analysis and of coverage (ADR 0060); <c>[]</c> leaves nothing out.
    /// <c>BranchRetentionRules</c> overrides the server's branch removal rules (an empty list removes no branch);
    /// <c>ClearBranchRetentionRules</c> goes back to the server's (ADR 0061).
    /// </summary>
    public sealed record UpdateProjectRequest(
        string? Name,
        string? RepoUrl,
        string? MainBranch,
        IReadOnlyList<string>? DisabledRules = null,
        RuleSettings? RuleSettings = null,
        int? ActiveBranchWindowDays = null,
        bool ClearActiveBranchWindowDays = false,
        QualityGatePolicy? QualityGate = null,
        bool ClearQualityGate = false,
        SeverityOverrides? SeverityOverrides = null,
        IReadOnlyList<string>? AnalysisExclusions = null,
        IReadOnlyList<string>? CoverageExclusions = null,
        IReadOnlyList<BranchRetentionRule>? BranchRetentionRules = null,
        bool ClearBranchRetentionRules = false);

    /// <summary>The token is returned only here and on rotation; the server keeps just its hash.</summary>
    public sealed record ProjectTokenResponse(Guid Id, string Name, string MainBranch, string Token);

    public sealed record ProjectSettings(
        Guid Id,
        string Name,
        string? RepoUrl,
        string MainBranch,
        IReadOnlyList<string> DisabledRules,
        RuleSettings RuleSettings,
        int? ActiveBranchWindowDays,
        QualityGatePolicy? QualityGate = null,
        SeverityOverrides? SeverityOverrides = null,
        IReadOnlyList<string>? AnalysisExclusions = null,
        IReadOnlyList<string>? CoverageExclusions = null,
        IReadOnlyList<BranchRetentionRule>? BranchRetentionRules = null);

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder api)
    {
        var admin = api.MapGroup("/admin").RequireAuthorization(LydiusAuthentication.AdminPolicy);

        admin.MapPost("/projects", CreateProjectAsync);

        admin.MapPatch("/projects/{id:guid}", UpdateProjectAsync);

        admin.MapDelete("/projects/{id:guid}", DeleteProjectAsync);

        admin.MapPost("/projects/{id:guid}/token", RegenerateTokenAsync);

        admin.MapUserEndpoints();
        admin.MapServerSettingsEndpoints();
        admin.MapOidcProviderEndpoints();

        return api;
    }

    private static async Task<IResult> CreateProjectAsync(CreateProjectRequest request, LydiusDbContext db, TimeProvider time, LiveUpdates live, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? "";
        var mainBranch = string.IsNullOrWhiteSpace(request.MainBranch) ? "main" : request.MainBranch.Trim();
        var repoUrl = NullIfBlank(request.RepoUrl);
        if (Validate(name, repoUrl, mainBranch) is { } errors)
        {
            return Results.ValidationProblem(errors);
        }

        if (await db.Projects.AnyAsync(p => p.Name == name, ct))
        {
            return NameTaken(name);
        }

        var token = ProjectTokens.Generate();
        var project = new Project
        {
            Id = Guid.CreateVersion7(time.GetUtcNow()),
            Name = name,
            RepoUrl = repoUrl,
            MainBranch = mainBranch,
            TokenHash = ProjectTokens.Hash(token),
            CreatedAt = time.GetUtcNow(),
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        await live.PublishAsync(LiveUpdates.ProjectKind, project.Id);

        return Results.Created($"/api/projects/{project.Id}", new ProjectTokenResponse(project.Id, project.Name, project.MainBranch, token));
    }

    private static async Task<IResult> UpdateProjectAsync(Guid id, UpdateProjectRequest request, LydiusDbContext db, IRuleRegistry rules, LiveUpdates live, CancellationToken ct)
    {
        var project = await db.Projects.FindAsync([id], ct);
        if (project is null)
        {
            return Results.NotFound();
        }

        var name = request.Name?.Trim() ?? project.Name;
        var mainBranch = request.MainBranch?.Trim() ?? project.MainBranch;
        var repoUrl = request.RepoUrl is null ? project.RepoUrl : NullIfBlank(request.RepoUrl);
        if (Validate(name, repoUrl, mainBranch) is { } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var (ruleSettings, ruleErrors) = ValidateRules(request, project, rules);
        if (ruleErrors is not null)
        {
            return Results.ValidationProblem(ruleErrors);
        }

        SeverityOverrides? severityOverrides = null;
        if (request.SeverityOverrides is not null)
        {
            (severityOverrides, var overrideErrors) = RuleSettingsValidator.ValidateSeverityOverrides(
                rules, request.SeverityOverrides, project.SeverityOverrides, dropDefaults: false);
            if (overrideErrors is not null)
            {
                return Results.ValidationProblem(overrideErrors);
            }
        }

        if (name != project.Name && await db.Projects.AnyAsync(p => p.Name == name && p.Id != id, ct))
        {
            return NameTaken(name);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (mainBranch != project.MainBranch)
        {
            // The main branch is the baseline for new branches and the one the overview shows.
            await db.Branches
                .Where(b => b.ProjectId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(b => b.IsMain, b => b.Name == mainBranch), ct);
        }

        project.Name = name;
        project.RepoUrl = repoUrl;
        project.MainBranch = mainBranch;
        ApplyRules(project, request, ruleSettings, rules);
        if (severityOverrides is not null)
        {
            project.SeverityOverrides = severityOverrides;
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await live.PublishAsync(LiveUpdates.ProjectKind, id);

        return Results.Ok(new ProjectSettings(
            project.Id,
            project.Name,
            project.RepoUrl,
            project.MainBranch,
            RuleSelection.DisabledRules(rules, project.DisabledRules, project.EnabledRules),
            project.RuleSettings,
            project.ActiveBranchWindowDays,
            project.QualityGate,
            project.SeverityOverrides,
            project.AnalysisExclusions,
            project.CoverageExclusions,
            project.BranchRetentionRules));
    }

    private static async Task<IResult> DeleteProjectAsync(Guid id, LydiusDbContext db, LiveUpdates live, CancellationToken ct)
    {
        // Branches, analyses, findings and issues go with it (cascading foreign keys).
        var deleted = await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync(ct);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        await live.PublishAsync(LiveUpdates.ProjectKind, id);
        return Results.NoContent();
    }

    private static async Task<IResult> RegenerateTokenAsync(Guid id, LydiusDbContext db, CancellationToken ct)
    {
        var project = await db.Projects.FindAsync([id], ct);
        if (project is null)
        {
            return Results.NotFound();
        }

        var token = ProjectTokens.Generate();
        project.TokenHash = ProjectTokens.Hash(token);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new ProjectTokenResponse(project.Id, project.Name, project.MainBranch, token));
    }

    /// <summary>
    /// Checks the rule changes of <paramref name="request"/>: turned-off rules, rule settings, active branch window, and quality gate.
    /// Returns the merged rule settings (null when the request leaves them as they are) or the errors.
    /// </summary>
    private static (RuleSettings? Settings, Dictionary<string, string[]>? Errors) ValidateRules(
        UpdateProjectRequest request, Project project, IRuleRegistry rules)
    {
        if (request.DisabledRules is not null
            && RuleSettingsValidator.ValidateDisabledRules(rules, request.DisabledRules!, [.. project.DisabledRules, .. project.EnabledRules]) is { } disabledErrors)
        {
            return (null, disabledErrors);
        }

        RuleSettings? ruleSettings = null;
        if (request.RuleSettings is not null)
        {
            (ruleSettings, var settingErrors) = RuleSettingsValidator.ValidateSettings(rules, request.RuleSettings, project.RuleSettings);
            if (settingErrors is not null)
            {
                return (null, settingErrors);
            }
        }

        if (ValidateExclusions(request) is { } exclusionErrors)
        {
            return (null, exclusionErrors);
        }

        if (!request.ClearActiveBranchWindowDays && request.ActiveBranchWindowDays is { } window && !BranchWindowLimits.IsValid(window))
        {
            return (null, new Dictionary<string, string[]>
            {
                ["activeBranchWindowDays"] = [$"Must be between {BranchWindowLimits.MinimumDays} and {BranchWindowLimits.MaximumDays} days (0 shows all)."],
            });
        }

        if (!request.ClearQualityGate && request.QualityGate is not null
            && QualityGatePolicyValidator.Validate(request.QualityGate) is { } gateErrors)
        {
            return (null, gateErrors);
        }

        if (!request.ClearBranchRetentionRules && request.BranchRetentionRules is not null
            && BranchRetention.Validate(request.BranchRetentionRules, "branchRetentionRules") is { } retentionErrors)
        {
            return (null, retentionErrors);
        }

        return (ruleSettings, null);
    }

    private static Dictionary<string, string[]>? ValidateExclusions(UpdateProjectRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.AnalysisExclusions is not null && PathExclusions.Validate(request.AnalysisExclusions!) is { } analysisError)
        {
            errors["analysisExclusions"] = [analysisError];
        }

        if (request.CoverageExclusions is not null && PathExclusions.Validate(request.CoverageExclusions!) is { } coverageError)
        {
            errors["coverageExclusions"] = [coverageError];
        }

        return errors.Count > 0 ? errors : null;
    }

    /// <summary>Applies the validated rule and quality gate changes of <paramref name="request"/> to <paramref name="project"/>.</summary>
    private static void ApplyRules(Project project, UpdateProjectRequest request, RuleSettings? ruleSettings, IRuleRegistry rules)
    {
        if (request.DisabledRules is not null)
        {
            (project.DisabledRules, project.EnabledRules) = RuleSelection.Split(rules, request.DisabledRules, project.EnabledRules);
        }

        if (ruleSettings is not null)
        {
            project.RuleSettings = ruleSettings;
        }

        if (request.AnalysisExclusions is not null)
        {
            project.AnalysisExclusions = [.. PathExclusions.Normalize(request.AnalysisExclusions)];
        }

        if (request.CoverageExclusions is not null)
        {
            project.CoverageExclusions = [.. PathExclusions.Normalize(request.CoverageExclusions)];
        }

        if (request.ClearActiveBranchWindowDays)
        {
            project.ActiveBranchWindowDays = null;
        }
        else if (request.ActiveBranchWindowDays is { } windowDays)
        {
            project.ActiveBranchWindowDays = windowDays;
        }

        if (request.ClearQualityGate)
        {
            project.QualityGate = null;
        }
        else if (request.QualityGate is { } qualityGate)
        {
            project.QualityGate = QualityGatePolicyValidator.Normalize(qualityGate);
        }

        if (request.ClearBranchRetentionRules)
        {
            project.BranchRetentionRules = null;
        }
        else if (request.BranchRetentionRules is { } branchRetentionRules)
        {
            project.BranchRetentionRules = BranchRetention.Normalize(branchRetentionRules);
        }
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Dictionary<string, string[]>? Validate(string name, string? repoUrl, string mainBranch)
    {
        var errors = new Dictionary<string, string[]>();
        if (name.Length is 0 or > 200)
        {
            errors["name"] = ["A name of 1 to 200 characters is required."];
        }

        if (mainBranch.Length is 0 or > 255)
        {
            errors["mainBranch"] = ["A branch name of 1 to 255 characters is required."];
        }

        if (repoUrl is not null && (repoUrl.Length > 2000 || !Uri.TryCreate(repoUrl, UriKind.Absolute, out _)))
        {
            errors["repoUrl"] = ["Must be an absolute URL."];
        }

        return errors.Count > 0 ? errors : null;
    }

    private static IResult NameTaken(string name) =>
        Results.Problem($"A project named '{name}' already exists.", statusCode: StatusCodes.Status409Conflict);
}
