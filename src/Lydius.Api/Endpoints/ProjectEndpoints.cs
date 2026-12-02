using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Endpoints;

internal static class ProjectEndpoints
{
    public sealed record ProjectDto(Guid Id, string Name, string? RepoUrl, DateTimeOffset CreatedAt);

    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder api)
    {
        var projects = api.MapGroup("/projects");

        projects.MapGet("/", async (LydiusDbContext db, CancellationToken ct) =>
            await db.Projects
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new ProjectDto(p.Id, p.Name, p.RepoUrl, p.CreatedAt))
                .ToListAsync(ct));

        return api;
    }
}
