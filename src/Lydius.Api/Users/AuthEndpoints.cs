using Lydius.Api.Auth;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Users;

/// <summary>Dashboard sign-in with a session cookie (ADR 0012).</summary>
internal static class AuthEndpoints
{
    public const string SignInRateLimit = "sign-in";

    /// <summary>What the dashboard needs on load: who is signed in, and whether the setup assistant must run first.</summary>
    public sealed record SessionResponse(CurrentUser? User, bool SetupRequired);

    public sealed record SignInRequest(string? UserName, string? Password);

    public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

    /// <summary>Only the fields given change.</summary>
    public sealed record PreferencesRequest(string? Theme, NotificationPreferencesRequest? Notifications, OverviewPreferencesRequest? Overview);

    public sealed record NotificationPreferencesRequest(bool? MainGateFailed, bool? MergeRequestGateFailed);

    /// <summary>
    /// The projects to hide from the overview's table and the places of its panels: whole lists, replacing the saved
    /// ones. An empty layout goes back to the default.
    /// </summary>
    public sealed record OverviewPreferencesRequest(IReadOnlyList<Guid>? HiddenProjects, IReadOnlyList<OverviewPanel?>? Layout);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapGet("/session", GetSessionAsync).AllowAnonymous();

        auth.MapPost("/sign-in", SignInAsync).AllowAnonymous().RequireRateLimiting(SignInRateLimit);

        auth.MapPost("/sign-out", async (HttpContext context) =>
        {
            await context.SignOutAsync(LydiusAuthentication.CookieScheme);
            return Results.NoContent();
        }).AllowAnonymous();

        auth.MapPost("/password", ChangePasswordAsync).RequireAuthorization(LydiusAuthentication.UserPolicy).RequireRateLimiting(SignInRateLimit);

        // The signed-in user's own dashboard preferences: theme (ADR 0027), notifications (ADR 0028), and the overview's
        // hidden projects (ADR 0042) and layout (ADR 0080).
        auth.MapPut("/preferences", SetPreferencesAsync).RequireAuthorization(LydiusAuthentication.UserPolicy);

        return api;
    }

    private static async Task<SessionResponse> GetSessionAsync(HttpContext context, UserAccounts accounts, SetupTokens setupTokens, LydiusDbContext db, CancellationToken ct)
    {
        var id = UserAccounts.GetUserId(context.User);
        var user = id is null ? null : await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct);
        var setupRequired = user is null && !await accounts.AnyAsync(ct);
        if (setupRequired)
        {
            // The assistant is about to ask for the token: make sure there is one in the log.
            await setupTokens.EnsureAsync(always: false, ct);
        }

        return new SessionResponse(user is null ? null : UserAccounts.ToCurrentUser(user), setupRequired);
    }

    private static async Task<IResult> SignInAsync(SignInRequest request, HttpContext context, UserAccounts accounts, LydiusDbContext db, TimeProvider time, CancellationToken ct)
    {
        var user = await accounts.VerifyAsync(request.UserName, request.Password, ct);
        if (user is null)
        {
            return Results.Problem("Wrong user name or password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        user.LastSignInAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await SessionValidator.SignInAsync(context, user);
        return Results.Ok(UserAccounts.ToCurrentUser(user));
    }

    private static async Task<IResult> ChangePasswordAsync(ChangePasswordRequest request, HttpContext context, LydiusDbContext db, CancellationToken ct)
    {
        var id = UserAccounts.GetUserId(context.User);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        var errors = new Dictionary<string, string[]>();
        // A user created by an OpenID Connect sign-in sets a first password without one to confirm (ADR 0053).
        if (UserAccounts.HasPassword(user) && !UserAccounts.CheckPassword(user, request.CurrentPassword))
        {
            errors["currentPassword"] = ["The current password is wrong."];
        }

        UserAccounts.ValidatePassword(request.NewPassword, errors, "newPassword");
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        // A new stamp signs out every other session; this one gets a fresh cookie.
        UserAccounts.SetPassword(user, request.NewPassword!);
        await db.SaveChangesAsync(ct);
        await SessionValidator.SignInAsync(context, user);
        return Results.NoContent();
    }

    private static async Task<IResult> SetPreferencesAsync(PreferencesRequest request, HttpContext context, LydiusDbContext db, CancellationToken ct)
    {
        var id = UserAccounts.GetUserId(context.User);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        var notifications = request.Notifications;
        var hiddenProjects = request.Overview?.HiddenProjects;
        var layout = request.Overview?.Layout;
        var nothing = request.Theme is null && notifications?.MainGateFailed is null && notifications?.MergeRequestGateFailed is null
            && hiddenProjects is null && layout is null;
        if (nothing || (request.Theme is not null && !UserThemes.All.Contains(request.Theme)))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["theme"] = [$"One of {string.Join(", ", UserThemes.All)} is required."],
            });
        }

        if (layout is not null && OverviewLayouts.Validate(layout) is { } layoutError)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["overview.layout"] = [layoutError] });
        }

        user.Theme = request.Theme ?? user.Theme;
        user.NotifyMainGateFailed = notifications?.MainGateFailed ?? user.NotifyMainGateFailed;
        user.NotifyMergeRequestGateFailed = notifications?.MergeRequestGateFailed ?? user.NotifyMergeRequestGateFailed;
        if (hiddenProjects is not null)
        {
            // Only projects that exist, once each, so the list cannot grow past the number of projects.
            var requested = hiddenProjects.Distinct().ToList();
            var existing = await db.Projects.Where(p => requested.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);
            user.HiddenOverviewProjectIds = requested.Where(existing.Contains).ToList();
        }

        if (layout is not null)
        {
            user.OverviewLayout = layout.Count == 0 ? null : [.. layout.OfType<OverviewPanel>()];
        }

        await db.SaveChangesAsync(ct);
        return Results.Ok(UserAccounts.ToCurrentUser(user));
    }
}
