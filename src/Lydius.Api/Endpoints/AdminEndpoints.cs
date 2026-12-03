using Lydius.Api.Auth;
using Lydius.Api.Users;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Endpoints;

/// <summary>Project and user management: the server admin key or a signed-in admin.</summary>
internal static class AdminEndpoints
{
    public sealed record CreateProjectRequest(string Name, string? RepoUrl, string? MainBranch);

    /// <summary>The token is returned only here and on rotation; the server keeps just its hash.</summary>
    public sealed record ProjectTokenResponse(Guid Id, string Name, string MainBranch, string Token);

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder api)
    {
        var admin = api.MapGroup("/admin").RequireAuthorization(LydiusAuthentication.AdminPolicy);

        admin.MapPost("/projects", async (CreateProjectRequest request, LydiusDbContext db, TimeProvider time, CancellationToken ct) =>
        {
            var name = request.Name?.Trim();
            var mainBranch = string.IsNullOrWhiteSpace(request.MainBranch) ? "main" : request.MainBranch.Trim();
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrEmpty(name) || name.Length > 200)
            {
                errors["name"] = ["A name of 1 to 200 characters is required."];
            }

            if (mainBranch.Length > 255)
            {
                errors["mainBranch"] = ["At most 255 characters."];
            }

            if (request.RepoUrl is { } url && (url.Length > 2000 || !Uri.TryCreate(url, UriKind.Absolute, out _)))
            {
                errors["repoUrl"] = ["Must be an absolute URL."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            if (await db.Projects.AnyAsync(p => p.Name == name, ct))
            {
                return Results.Problem($"A project named '{name}' already exists.", statusCode: StatusCodes.Status409Conflict);
            }

            var token = ProjectTokens.Generate();
            var project = new Project
            {
                Id = Guid.CreateVersion7(time.GetUtcNow()),
                Name = name!,
                RepoUrl = request.RepoUrl,
                MainBranch = mainBranch,
                TokenHash = ProjectTokens.Hash(token),
                CreatedAt = time.GetUtcNow(),
            };
            db.Projects.Add(project);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/projects/{project.Id}", new ProjectTokenResponse(project.Id, project.Name, project.MainBranch, token));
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

        return api;
    }
}
