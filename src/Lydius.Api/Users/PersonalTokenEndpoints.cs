using Lydius.Api.Auth;
using Lydius.Api.Endpoints;
using Lydius.Api.Settings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Users;

/// <summary>The signed-in user's personal access tokens, for the MCP endpoint (ADR 0031).</summary>
internal static class PersonalTokenEndpoints
{
    public sealed record PersonalTokenSummary(Guid Id, string Name, string Hint, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, DateTimeOffset? LastUsedAt);

    /// <summary>Whether admins turned the MCP endpoint on, where it is, and the user's tokens (newest first).</summary>
    public sealed record PersonalTokensResponse(bool McpEnabled, Uri McpUrl, IReadOnlyList<PersonalTokenSummary> Tokens);

    /// <param name="ExpiresInDays">1 to 365; null for a token that does not expire.</param>
    public sealed record CreatePersonalTokenRequest(string? Name, int? ExpiresInDays);

    /// <summary>The token is returned only here; the server keeps just its hash.</summary>
    public sealed record CreatedPersonalTokenResponse(PersonalTokenSummary Token, string Value);

    public const int MaxExpiresInDays = 365;

    public static IEndpointRouteBuilder MapPersonalTokenEndpoints(this IEndpointRouteBuilder api)
    {
        var tokens = api.MapGroup("/auth/tokens").RequireAuthorization(LydiusAuthentication.UserPolicy);

        tokens.MapGet("/", async (HttpContext context, IConfiguration configuration, LydiusDbContext db, CancellationToken ct) =>
        {
            var userId = UserAccounts.GetUserId(context.User);
            var list = await db.PersonalAccessTokens
                .AsNoTracking()
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new PersonalTokenSummary(t.Id, t.Name, t.Hint, t.CreatedAt, t.ExpiresAt, t.LastUsedAt))
                .ToListAsync(ct);
            return new PersonalTokensResponse(await ServerSettingsStore.McpEnabledAsync(db, ct), McpUrl(context.Request, configuration), list);
        });

        tokens.MapPost("/", async (CreatePersonalTokenRequest request, HttpContext context, LydiusDbContext db, TimeProvider time, CancellationToken ct) =>
        {
            if (!await ServerSettingsStore.McpEnabledAsync(db, ct))
            {
                return Results.Problem(
                    "The MCP endpoint is turned off on this server. An admin can turn it on in Settings → Server.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var name = string.IsNullOrWhiteSpace(request.Name) ? "MCP" : request.Name.Trim();
            var errors = new Dictionary<string, string[]>();
            if (name.Length > PersonalAccessToken.MaxNameLength)
            {
                errors["name"] = [$"At most {PersonalAccessToken.MaxNameLength} characters."];
            }

            if (request.ExpiresInDays is < 1 or > MaxExpiresInDays)
            {
                errors["expiresInDays"] = [$"From 1 to {MaxExpiresInDays} days, or none for a token that does not expire."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var userId = UserAccounts.GetUserId(context.User)!.Value;
            if (await db.PersonalAccessTokens.CountAsync(t => t.UserId == userId, ct) >= PersonalAccessToken.MaxPerUser)
            {
                return Results.Problem(
                    $"You have {PersonalAccessToken.MaxPerUser} tokens already. Revoke one you no longer use first.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var now = time.GetUtcNow();
            var value = PersonalAccessTokens.Generate();
            var token = new PersonalAccessToken
            {
                Id = Guid.CreateVersion7(now),
                UserId = userId,
                Name = name,
                TokenHash = PersonalAccessTokens.Hash(value),
                Hint = PersonalAccessTokens.Hint(value),
                CreatedAt = now,
                ExpiresAt = request.ExpiresInDays is { } days ? now.AddDays(days) : null,
            };
            db.PersonalAccessTokens.Add(token);
            await db.SaveChangesAsync(ct);

            var summary = new PersonalTokenSummary(token.Id, token.Name, token.Hint, token.CreatedAt, token.ExpiresAt, null);
            return Results.Created($"/api/auth/tokens/{token.Id}", new CreatedPersonalTokenResponse(summary, value));
        });

        // Revoking works with MCP turned off too, so a token can be cut off whatever the setting.
        tokens.MapDelete("/{id:guid}", async (Guid id, HttpContext context, LydiusDbContext db, CancellationToken ct) =>
        {
            var userId = UserAccounts.GetUserId(context.User);
            var deleted = await db.PersonalAccessTokens.Where(t => t.Id == id && t.UserId == userId).ExecuteDeleteAsync(ct);
            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        });

        return api;
    }

    internal static Uri McpUrl(HttpRequest request, IConfiguration configuration) =>
        new(AnalysisEndpoints.DashboardUrl(request, configuration), "mcp");
}
