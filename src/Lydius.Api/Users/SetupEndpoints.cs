using Lydius.Api.Auth;
using Lydius.Data;

namespace Lydius.Api.Users;

/// <summary>
/// The initial configuration assistant: while the server has no users, whoever has the setup token (from the API's log
/// or <c>Lydius:SetupToken</c>) may create the first admin account, which is then signed in. After that the endpoint
/// only answers 409 (ADR 0012, 0013).
/// </summary>
internal static class SetupEndpoints
{
    public sealed record CreateAdminRequest(string? SetupToken, string? UserName, string? DisplayName, string? Password);

    public static IEndpointRouteBuilder MapSetupEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/setup/admin", async (CreateAdminRequest request, HttpContext context, UserAccounts accounts, SetupTokens setupTokens, LydiusDbContext db, TimeProvider time, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            UserAccounts.ValidateUserName(request.UserName, errors);
            UserAccounts.ValidateDisplayName(request.DisplayName, errors);
            UserAccounts.ValidatePassword(request.Password, errors);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await accounts.LockAsync(ct);
            if (await accounts.AnyAsync(ct))
            {
                return Results.Problem("Setup is already complete. Sign in instead.", statusCode: StatusCodes.Status409Conflict);
            }

            if (!await setupTokens.CheckAsync(request.SetupToken, ct))
            {
                return Results.ValidationProblem(
                    new Dictionary<string, string[]> { ["setupToken"] = ["Wrong setup token. Copy it from the API's log."] },
                    statusCode: StatusCodes.Status403Forbidden);
            }

            var user = accounts.NewUser(request.UserName!, request.DisplayName, request.Password!, isAdmin: true);
            user.LastSignInAt = time.GetUtcNow();
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
            await setupTokens.DeleteAsync(ct);
            await transaction.CommitAsync(ct);

            await SessionValidator.SignInAsync(context, user);
            return Results.Created("/api/auth/session", UserAccounts.ToCurrentUser(user));
        }).AllowAnonymous().RequireRateLimiting(AuthEndpoints.SignInRateLimit);

        return api;
    }
}
