using System.Security.Claims;
using Lydius.Api.Users;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Auth;

/// <summary>
/// Builds the session principal and checks it against the database on every request, so a deleted user, a changed
/// password or a removed admin role takes effect at once instead of when the cookie expires.
/// </summary>
internal static class SessionValidator
{
    public static ClaimsPrincipal CreatePrincipal(User user)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(LydiusAuthentication.SecurityStampClaim, user.SecurityStamp),
        ];
        if (user.IsAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, LydiusAuthentication.AdminRole));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, LydiusAuthentication.CookieScheme));
    }

    public static Task SignInAsync(HttpContext context, User user) =>
        context.SignInAsync(LydiusAuthentication.CookieScheme, CreatePrincipal(user));

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var id = context.Principal is { } principal ? UserAccounts.GetUserId(principal) : null;
        var stamp = context.Principal?.FindFirstValue(LydiusAuthentication.SecurityStampClaim);
        var db = context.HttpContext.RequestServices.GetRequiredService<LydiusDbContext>();
        var user = id is null
            ? null
            : await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, context.HttpContext.RequestAborted);

        if (user is null || user.SecurityStamp != stamp)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(LydiusAuthentication.CookieScheme);
            return;
        }

        // Role and name follow the database for this request, whatever the cookie was issued with.
        context.ReplacePrincipal(CreatePrincipal(user));
    }
}
