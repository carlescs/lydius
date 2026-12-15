using System.Security.Claims;
using Lydius.Api.Analyses;
using Lydius.Api.Auth;
using Lydius.Api.Dependencies;
using Lydius.Api.Live;
using Lydius.Api.Notifications;
using Lydius.Api.Settings;
using Lydius.Core.Contracts;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Endpoints;

internal static class AnalysisEndpoints
{
    public static IEndpointRouteBuilder MapAnalysisEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/analyses", async (
            AnalysisUploadRequest request,
            ClaimsPrincipal user,
            AnalysisService service,
            PushNotificationQueue notifications,
            PackageMetadataQueue metadataQueue,
            LiveUpdates live,
            HttpRequest http,
            IConfiguration configuration,
            CancellationToken ct) =>
        {
            var errors = AnalysisUploadValidator.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var normalized = request with { Findings = request.Findings ?? [], Dependencies = request.Dependencies ?? [] };
            var dashboardUrl = DashboardUrl(http, configuration);
            var response = await service.ProcessAsync(user.GetProjectId(), normalized, dashboardUrl, ct);
            await live.PublishAsync(LiveUpdates.AnalysisKind, user.GetProjectId());
            if (response.Gate == GateStatus.Failed)
            {
                // Sent in the background: the CLI does not wait for push services (ADR 0028).
                notifications.Enqueue(new AnalysisNotification(response.AnalysisId, dashboardUrl));
            }

            if (normalized.Dependencies.Count > 0)
            {
                metadataQueue.EnqueueRange(normalized.Dependencies
                    .Select(d => PackageKey.TryNormalize(d.Ecosystem, d.Name, d.Version))
                    .OfType<PackageKey>());
            }

            return Results.Created($"/api/analyses/{response.AnalysisId}", response);
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        // After the upload, the CLI sends the code that now stands where each fixed finding's code was (ADR 0041).
        api.MapPost("/analyses/{id:guid}/fixes", async (
            Guid id, FixesUploadRequest request, ClaimsPrincipal user, FixSnippetService service, CancellationToken ct) =>
        {
            var result = await service.StoreAsync(user.GetProjectId(), id, request, ct);
            return result switch
            {
                null => Results.NotFound(),
                { Errors.Count: > 0 } => Results.ValidationProblem(result.Errors),
                _ => Results.Ok(new FixesUploadResponse(result.Stored)),
            };
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        // Before it uploads, the CLI asks what its scan will be compared with, to tell which lines are new (ADR 0051).
        api.MapGet("/project/baseline", async (
            string? branch, string? targetBranch, ClaimsPrincipal user, AnalysisService service, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(branch) || branch.Trim().Length > 255)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["branch"] = ["A branch name of 1 to 255 characters is required."] });
            }

            return await service.BaselineForAsync(user.GetProjectId(), branch, targetBranch, ct) is { } baseline
                ? Results.Ok(baseline)
                : Results.NoContent();
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        // The CLI asks which rules the token's project turned off, its rule parameters, the severities that replace
        // the rules' own and the paths it leaves out of the analysis and of coverage before it scans (ADR 0020, 0040, 0048, 0060).
        // The rules off by default count as turned off unless the project turned them on (ADR 0069), so CLIs need not know them.
        api.MapGet("/project/rules", async (ClaimsPrincipal user, LydiusDbContext db, IRuleRegistry rules, CancellationToken ct) =>
        {
            var projectId = user.GetProjectId();
            var project = await db.Projects
                .AsNoTracking()
                .Where(p => p.Id == projectId)
                .Select(p => new { p.DisabledRules, p.EnabledRules, p.RuleSettings, p.SeverityOverrides, p.AnalysisExclusions, p.CoverageExclusions })
                .SingleAsync(ct);
            var global = await ServerSettingsStore.SeverityOverridesAsync(db, ct);
            return new ProjectRulesResponse(
                RuleSelection.DisabledRules(rules, project.DisabledRules, project.EnabledRules),
                project.RuleSettings,
                SeverityOverrides.Merge(global, project.SeverityOverrides),
                project.AnalysisExclusions,
                project.CoverageExclusions);
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        return api;
    }

    /// <summary>
    /// The dashboard's base URL for links in summaries: <c>Lydius:PublicUrl</c> when set (behind a reverse
    /// proxy that rewrites the host), otherwise the URL the request came in on.
    /// </summary>
    internal static Uri DashboardUrl(HttpRequest request, IConfiguration configuration)
    {
        var configured = configuration["Lydius:PublicUrl"];
        var url = string.IsNullOrWhiteSpace(configured)
            ? $"{request.Scheme}://{request.Host}{request.PathBase}"
            : configured.Trim();
        return new Uri(url.EndsWith('/') ? url : url + "/");
    }
}
