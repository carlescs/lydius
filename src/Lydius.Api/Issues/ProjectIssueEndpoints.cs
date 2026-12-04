using System.Security.Claims;
using Lydius.Api.Auth;
using Lydius.Api.Endpoints;
using Lydius.Core.Findings;

namespace Lydius.Api.Issues;

/// <summary>The token's own project's open issues, for `lydius issues` and tools that fix them (ADR 0030).</summary>
internal static class ProjectIssueEndpoints
{
    public static IEndpointRouteBuilder MapProjectIssueEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/project/issues", async (
            [AsParameters] ProjectIssueFilter filter,
            ClaimsPrincipal user,
            IssueQueryService issues,
            HttpRequest http,
            IConfiguration configuration,
            CancellationToken ct) =>
        {
            var query = new IssueQuery(filter.Branch, filter.Severity, filter.Kind, filter.RuleId, filter.Path, filter.NewOnly ?? false, filter.Page, filter.PageSize);
            var result = await issues.ListAsync(user.GetProjectId(), query, AnalysisEndpoints.DashboardUrl(http, configuration), ct);
            return result is null
                ? Results.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "No analysis yet",
                    detail: string.IsNullOrWhiteSpace(filter.Branch)
                        ? "The project's main branch has no analysis yet."
                        : $"Branch '{filter.Branch}' has no analysis yet.")
                : Results.Ok(result);
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        api.MapGet("/project/issues/{id:long}", async (
            long id, ClaimsPrincipal user, IssueQueryService issues, HttpRequest http, IConfiguration configuration, CancellationToken ct) =>
        {
            var detail = await issues.GetAsync(user.GetProjectId(), id, AnalysisEndpoints.DashboardUrl(http, configuration), ct);
            return detail is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No such issue", detail: $"The project has no issue {id}.")
                : Results.Ok(detail);
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        return api;
    }
}

/// <summary>
/// Query string of <c>GET /api/project/issues</c>:
/// <c>?branch=main&amp;severity=High&amp;severity=Critical&amp;kind=Sast&amp;ruleId=X&amp;path=src/&amp;newOnly=true&amp;page=2&amp;pageSize=50</c>.
/// </summary>
internal sealed record ProjectIssueFilter(
    string? Branch, Severity[]? Severity, FindingKind[]? Kind, string? RuleId, string? Path, bool? NewOnly, int? Page, int? PageSize);
