using System.Security.Claims;
using Lydius.Api.Analyses;
using Lydius.Api.Auth;
using Lydius.Core.Contracts;

namespace Lydius.Api.Endpoints;

internal static class AnalysisEndpoints
{
    public static IEndpointRouteBuilder MapAnalysisEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/analyses", async (AnalysisUploadRequest request, ClaimsPrincipal user, AnalysisService service, CancellationToken ct) =>
        {
            var errors = AnalysisUploadValidator.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var normalized = request with { Findings = request.Findings ?? [], Dependencies = request.Dependencies ?? [] };
            var response = await service.ProcessAsync(user.GetProjectId(), normalized, ct);
            return Results.Created($"/api/analyses/{response.AnalysisId}", response);
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        return api;
    }
}
