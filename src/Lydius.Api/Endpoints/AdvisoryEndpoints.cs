using Lydius.Api.Advisories;
using Lydius.Api.Auth;
using Lydius.Core.Contracts;

namespace Lydius.Api.Endpoints;

internal static class AdvisoryEndpoints
{
    public static IEndpointRouteBuilder MapAdvisoryEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/advisories/query", async (AdvisoryQueryRequest request, AdvisoryQueryService service, CancellationToken ct) =>
        {
            var packages = request.Packages ?? [];
            if (packages.Count > AdvisoryQueryRequest.MaxPackages)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["packages"] = [$"At most {AdvisoryQueryRequest.MaxPackages} packages per request."],
                });
            }

            if (packages.Any(p => p is null || string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.Version)))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["packages"] = ["Every package needs an ecosystem, a name and a version."],
                });
            }

            return Results.Ok(new AdvisoryQueryResponse(await service.QueryAsync(packages, ct)));
        })
        .RequireAuthorization(LydiusAuthentication.ProjectPolicy);

        return api;
    }
}
