using Lydius.Api.Auth;
using Lydius.Api.Rules;
using Lydius.Api.Settings;
using Lydius.Api.Users;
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
    /// <c>DisabledRules</c> replaces the list of rules turned off (catalog ids); an empty list turns every rule on.
    /// <c>RuleSettings</c> replaces the values of rule parameters (rule id → parameter → value), checked against the plugins'
    /// parameter definitions; values equal to a default are not stored (ADR 0040).
    /// <c>ActiveBranchWindowDays</c> overrides the global window (<c>0</c> shows all); <c>ClearActiveBranchWindowDays</c> resets to the global default.
    /// </summary>
    public sealed record UpdateProjectRequest(
        string? Name,
        string? RepoUrl,
        string? MainBranch,
        IReadOnlyList<string>? DisabledRules = null,
        RuleSettings? RuleSettings = null,
        int? ActiveBranchWindowDays = null,
        bool ClearActiveBranchWindowDays = false);

    /// <summary>The token is returned only here and on rotation; the server keeps just its hash.</summary>
    public sealed record ProjectTokenResponse(Guid Id, string Name, string MainBranch, string Token);

    public sealed record ProjectSettings(
        Guid Id,
        string Name,
        string? RepoUrl,
        string MainBranch,
        IReadOnlyList<string> DisabledRules,
        RuleSettings RuleSettings,
        int? ActiveBranchWindowDays);

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder api)
    {
        var admin = api.MapGroup("/admin").RequireAuthorization(LydiusAuthentication.AdminPolicy);

        admin.MapPost("/projects", async (CreateProjectRequest request, LydiusDbContext db, TimeProvider time, CancellationToken ct) =>
        {
            var name = request.Name?.Trim() ?? "";
            var mainBranch = string.IsNullOrWhiteSpace(request.MainBranch) ? "main" : request.MainBranch.Trim();
            var repoUrl = string.IsNullOrWhiteSpace(request.RepoUrl) ? null : request.RepoUrl.Trim();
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

            return Results.Created($"/api/projects/{project.Id}", new ProjectTokenResponse(project.Id, project.Name, project.MainBranch, token));
        });

        admin.MapPatch("/projects/{id:guid}", async (Guid id, UpdateProjectRequest request, LydiusDbContext db, IRuleRegistry rules, CancellationToken ct) =>
        {
            var project = await db.Projects.FindAsync([id], ct);
            if (project is null)
            {
                return Results.NotFound();
            }

            var name = request.Name?.Trim() ?? project.Name;
            var mainBranch = request.MainBranch?.Trim() ?? project.MainBranch;
            var repoUrl = request.RepoUrl is null ? project.RepoUrl : string.IsNullOrWhiteSpace(request.RepoUrl) ? null : request.RepoUrl.Trim();
            if (Validate(name, repoUrl, mainBranch) is { } errors)
            {
                return Results.ValidationProblem(errors);
            }

            if (request.DisabledRules is not null
                && RuleSettingsValidator.ValidateDisabledRules(rules, request.DisabledRules!, project.DisabledRules) is { } ruleErrors)
            {
                return Results.ValidationProblem(ruleErrors);
            }

            RuleSettings? ruleSettings = null;
            if (request.RuleSettings is not null)
            {
                (ruleSettings, var settingErrors) = RuleSettingsValidator.ValidateSettings(rules, request.RuleSettings, project.RuleSettings);
                if (settingErrors is not null)
                {
                    return Results.ValidationProblem(settingErrors);
                }
            }

            if (!request.ClearActiveBranchWindowDays && request.ActiveBranchWindowDays is { } window && !BranchWindowLimits.IsValid(window))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["activeBranchWindowDays"] = [$"Must be between {BranchWindowLimits.MinimumDays} and {BranchWindowLimits.MaximumDays} days (0 shows all)."],
                });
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
            if (request.DisabledRules is not null)
            {
                project.DisabledRules = [.. request.DisabledRules.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
            }

            if (ruleSettings is not null)
            {
                project.RuleSettings = ruleSettings;
            }

            if (request.ClearActiveBranchWindowDays)
            {
                project.ActiveBranchWindowDays = null;
            }
            else if (request.ActiveBranchWindowDays is { } windowDays)
            {
                project.ActiveBranchWindowDays = windowDays;
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Results.Ok(new ProjectSettings(
                project.Id,
                project.Name,
                project.RepoUrl,
                project.MainBranch,
                project.DisabledRules,
                project.RuleSettings,
                project.ActiveBranchWindowDays));
        });

        admin.MapDelete("/projects/{id:guid}", async (Guid id, LydiusDbContext db, CancellationToken ct) =>
        {
            // Branches, analyses, findings and issues go with it (cascading foreign keys).
            var deleted = await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync(ct);
            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        });

        admin.MapPost("/projects/{id:guid}/token", async (Guid id, LydiusDbContext db, CancellationToken ct) =>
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
        });

        admin.MapUserEndpoints();
        admin.MapServerSettingsEndpoints();

        return api;
    }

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
