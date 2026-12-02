using System.Security.Claims;
using Lydius.Api.Analyses;
using Lydius.Api.Auth;
using Lydius.Core.Contracts;

namespace Lydius.Api.Endpoints;

internal static class AnalysisEndpoints
{
    public static IEndpointRouteBuilder MapAnalysisEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/analyses", async (
            AnalysisUploadRequest request, ClaimsPrincipal user, AnalysisService service, HttpRequest http, IConfiguration configuration, CancellationToken ct) =>
        {
            var errors = AnalysisUploadValidator.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var normalized = request with { Findings = request.Findings ?? [], Dependencies = request.Dependencies ?? [] };
            var response = await service.ProcessAsync(user.GetProjectId(), normalized, DashboardUrl(http, configuration), ct);
            return Results.Created($"/api/analyses/{response.AnalysisId}", response);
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
