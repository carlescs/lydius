using Lydius.Api.Auth;
using Lydius.Data;

namespace Lydius.Api.Users;

/// <summary>
/// The initial configuration assistant: while the server has no users, anyone who reaches it may create the first
/// admin account, which is then signed in. After that the endpoint only answers 409 (ADR 0012).
/// </summary>
internal static class SetupEndpoints
{
    public sealed record CreateAdminRequest(string? UserName, string? DisplayName, string? Password);

    public static IEndpointRouteBuilder MapSetupEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/setup/admin", async (CreateAdminRequest request, HttpContext context, UserAccounts accounts, LydiusDbContext db, TimeProvider time, CancellationToken ct) =>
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

            var user = accounts.NewUser(request.UserName!, request.DisplayName, request.Password!, isAdmin: true);
            user.LastSignInAt = time.GetUtcNow();
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            await SessionValidator.SignInAsync(context, user);
            return Results.Created("/api/auth/session", UserAccounts.ToCurrentUser(user));
        }).RequireRateLimiting(AuthEndpoints.SignInRateLimit);

        return api;
    }
}
