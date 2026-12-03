using Lydius.Api.Auth;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Users;

/// <summary>User management under <c>/api/admin/users</c>: the admin key or a signed-in admin.</summary>
internal static class UserEndpoints
{
    public sealed record CreateUserRequest(string? UserName, string? DisplayName, string? Password, bool IsAdmin);

    /// <summary>Only the fields given change.</summary>
    public sealed record UpdateUserRequest(string? DisplayName, bool? IsAdmin);

    public sealed record SetPasswordRequest(string? Password);

    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder admin)
    {
        var users = admin.MapGroup("/users");

        users.MapGet("/", async (LydiusDbContext db, CancellationToken ct) =>
            (await db.Users.AsNoTracking().OrderBy(u => u.NormalizedUserName).ToListAsync(ct)).Select(UserAccounts.ToSummary).ToList());

        users.MapPost("/", async (CreateUserRequest request, UserAccounts accounts, LydiusDbContext db, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            UserAccounts.ValidateUserName(request.UserName, errors);
            UserAccounts.ValidateDisplayName(request.DisplayName, errors);
            UserAccounts.ValidatePassword(request.Password, errors);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            if (await accounts.NameTakenAsync(request.UserName!, ct))
            {
                return Results.Problem($"The user name '{request.UserName!.Trim()}' is taken.", statusCode: StatusCodes.Status409Conflict);
            }

            var user = accounts.NewUser(request.UserName!, request.DisplayName, request.Password!, request.IsAdmin);
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Created meanwhile by another request; the unique index caught it.
                return Results.Problem($"The user name '{user.UserName}' is taken.", statusCode: StatusCodes.Status409Conflict);
            }

            return Results.Created($"/api/admin/users/{user.Id}", UserAccounts.ToSummary(user));
        });

        users.MapPatch("/{id:guid}", async (Guid id, UpdateUserRequest request, HttpContext context, UserAccounts accounts, LydiusDbContext db, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            UserAccounts.ValidateDisplayName(request.DisplayName, errors);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await accounts.LockAsync(ct);
            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
            if (user is null)
            {
                return Results.NotFound();
            }

            if (request.IsAdmin == false && user.IsAdmin)
            {
                if (UserAccounts.GetUserId(context.User) == id)
                {
                    return Results.Problem("You cannot remove your own admin role.", statusCode: StatusCodes.Status409Conflict);
                }

                if (!await accounts.OtherAdminExistsAsync(id, ct))
                {
                    return Results.Problem("The last admin cannot lose the admin role.", statusCode: StatusCodes.Status409Conflict);
                }
            }

            if (request.DisplayName is not null)
            {
                user.DisplayName = UserAccounts.CleanDisplayName(request.DisplayName);
            }

            user.IsAdmin = request.IsAdmin ?? user.IsAdmin;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Ok(UserAccounts.ToSummary(user));
        });

        users.MapPost("/{id:guid}/password", async (Guid id, SetPasswordRequest request, LydiusDbContext db, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            UserAccounts.ValidatePassword(request.Password, errors);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
            if (user is null)
            {
                return Results.NotFound();
            }

            // Also signs the user out everywhere.
            UserAccounts.SetPassword(user, request.Password!);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        users.MapDelete("/{id:guid}", async (Guid id, HttpContext context, UserAccounts accounts, LydiusDbContext db, CancellationToken ct) =>
        {
            if (UserAccounts.GetUserId(context.User) == id)
            {
                return Results.Problem("You cannot delete your own account.", statusCode: StatusCodes.Status409Conflict);
            }

            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await accounts.LockAsync(ct);
            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
            if (user is null)
            {
                return Results.NotFound();
            }

            if (user.IsAdmin && !await accounts.OtherAdminExistsAsync(id, ct))
            {
                return Results.Problem("The last admin cannot be deleted.", statusCode: StatusCodes.Status409Conflict);
            }

            db.Users.Remove(user);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.NoContent();
        });

        return admin;
    }
}
