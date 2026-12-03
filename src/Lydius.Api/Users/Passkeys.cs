using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Lydius.Api.Users;

/// <summary>
/// WebAuthn passkeys for dashboard sign-in (ADR 0017), on ASP.NET Core Identity's <see cref="PasskeyHandler{TUser}"/>.
/// The relying party is the dashboard's own site: the host and origin of <c>Lydius:PublicUrl</c> when set, otherwise
/// those of the request (the dashboard is served from the API's origin, ADR 0003).
/// </summary>
internal static class Passkeys
{
    public const string CeremonyCookieName = "lydius.passkey";
    public const int MaxNameLength = 100;
    public const int MaxPerUser = 20;

    /// <summary>How long the browser has to answer a challenge.</summary>
    public static readonly TimeSpan CeremonyLifetime = TimeSpan.FromMinutes(5);

    public static IServiceCollection AddLydiusPasskeys(this IServiceCollection services)
    {
        services.AddIdentityCore<User>().AddUserStore<PasskeyUserStore>();
        services.AddScoped<IPasskeyHandler<User>, PasskeyHandler<User>>();
        services.AddOptions<IdentityPasskeyOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            var publicUrl = PublicUrl(configuration);
            options.ServerDomain = publicUrl?.Host;
            options.AuthenticatorTimeout = CeremonyLifetime;
            // Passkeys replace the password, so the authenticator must check who holds it (PIN, fingerprint, face)
            // and keep the credential itself, so sign-in needs no user name.
            options.UserVerificationRequirement = "required";
            options.ResidentKeyRequirement = "required";
            options.AttestationConveyancePreference = "none";
            options.ValidateOrigin = context => ValueTask.FromResult(IsAllowedOrigin(context, publicUrl));
        });
        return services;
    }

    /// <summary>Only the dashboard's own origin, never inside a frame of another site.</summary>
    private static bool IsAllowedOrigin(PasskeyOriginValidationContext context, Uri? publicUrl)
    {
        if (context.CrossOrigin || context.TopOrigin is not null)
        {
            return false;
        }

        return string.Equals(context.Origin, ExpectedOrigin(context.HttpContext.Request, publicUrl), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The origin passkeys are made for: <c>Lydius:PublicUrl</c>'s, or the request's when it is not set.</summary>
    public static string ExpectedOrigin(HttpRequest request, IConfiguration configuration) =>
        ExpectedOrigin(request, PublicUrl(configuration));

    private static string ExpectedOrigin(HttpRequest request, Uri? publicUrl) =>
        publicUrl is null ? $"{request.Scheme}://{request.Host}" : publicUrl.GetLeftPart(UriPartial.Authority);

    private static Uri? PublicUrl(IConfiguration configuration) =>
        Uri.TryCreate(configuration["Lydius:PublicUrl"], UriKind.Absolute, out var url) ? url : null;

    public static PasskeySummary ToSummary(UserPasskey passkey) =>
        new(System.Buffers.Text.Base64Url.EncodeToString(passkey.CredentialId), passkey.Name, passkey.CreatedAt, passkey.LastUsedAt, passkey.IsBackedUp);
}

/// <summary>A passkey in the account page's list. <see cref="Id"/> is the credential id, base64url-encoded.</summary>
public sealed record PasskeySummary(string Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, bool IsBackedUp);

/// <summary>
/// Keeps a WebAuthn ceremony's state (its challenge) between the options request and the browser's answer, in a
/// short-lived, encrypted, HttpOnly cookie. Each answer takes the state and clears the cookie, so the browser can use a
/// challenge once. Registration state is bound to the user who asked for it.
/// </summary>
internal sealed class PasskeyCeremonies(IDataProtectionProvider dataProtection)
{
    public static string SignIn => "sign-in";

    public static string Registration(Guid userId) => $"registration:{userId}";

    public void Begin(HttpContext context, string ceremony, string? state) =>
        context.Response.Cookies.Append(
            Passkeys.CeremonyCookieName,
            Protector(ceremony).Protect(state ?? string.Empty, Passkeys.CeremonyLifetime),
            CookieOptions(context));

    /// <summary>The state saved by <see cref="Begin"/> for this ceremony, or null when it is missing, expired or for another one.</summary>
    public string? Take(HttpContext context, string ceremony)
    {
        var cookie = context.Request.Cookies[Passkeys.CeremonyCookieName];
        if (cookie is null)
        {
            return null;
        }

        context.Response.Cookies.Delete(Passkeys.CeremonyCookieName, CookieOptions(context));
        try
        {
            return Protector(ceremony).Unprotect(cookie);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    private ITimeLimitedDataProtector Protector(string ceremony) =>
        dataProtection.CreateProtector("Lydius.Passkeys.Ceremony", ceremony).ToTimeLimitedDataProtector();

    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Secure = context.Request.IsHttps,
        Path = "/api/auth",
        MaxAge = Passkeys.CeremonyLifetime,
        IsEssential = true,
    };
}
