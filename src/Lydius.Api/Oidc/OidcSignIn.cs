using System.Text.Json;
using Lydius.Api.Auth;
using Lydius.Api.Users;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Oidc;

/// <summary>
/// Signing in with an OpenID Connect provider, and connecting one to the signed-in user (ADR 0053). The browser asks for
/// the provider's authorization URL and goes there; the provider sends it back to <c>/api/auth/oidc/callback</c>, which
/// signs in (or connects) and redirects to the dashboard. A user is only ever connected to a provider account from their
/// own account page: an email or name the provider sends never connects an existing user.
/// </summary>
internal static partial class OidcSignIn
{
    public const string CallbackPath = "/api/auth/oidc/callback";
    public const string FlowCookieName = "lydius.oidc";

    /// <summary>How long the person has to sign in at the provider.</summary>
    public static readonly TimeSpan FlowLifetime = TimeSpan.FromMinutes(10);

    public sealed record ProviderButton(Guid Id, string Name);

    public sealed record StartRequest(string? ReturnUrl);

    public sealed record StartResponse(string AuthorizationUrl);

    public sealed record ExternalLoginSummary(Guid ProviderId, string ProviderName, string? Email, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt);

    /// <summary>
    /// What the callback needs, kept in an encrypted cookie between the start and the callback. A connection also
    /// remembers who asked for it: the session cookie (<c>SameSite=Strict</c>) does not come along on the provider's redirect.
    /// </summary>
    internal sealed record FlowState(Guid ProviderId, string State, string Nonce, string CodeVerifier, string? ReturnUrl, Guid? LinkUserId, string? LinkSecurityStamp);

    /// <summary>The codes the dashboard turns into messages (<c>?oidcError=</c>).</summary>
    internal static class Errors
    {
        public const string Expired = "expired";
        public const string Cancelled = "cancelled";
        public const string Failed = "failed";
        public const string Unavailable = "unavailable";
        public const string NotConnected = "not-connected";
        public const string NameTaken = "name-taken";
        public const string ConnectedToOther = "connected-to-other";
        public const string AlreadyConnected = "already-connected";
    }

    public static IEndpointRouteBuilder MapOidcEndpoints(this IEndpointRouteBuilder api)
    {
        var oidc = api.MapGroup("/auth/oidc");

        // The sign-in page's buttons.
        oidc.MapGet("/providers", async (LydiusDbContext db, CancellationToken ct) =>
            await db.OidcProviders.AsNoTracking().Where(p => p.Enabled).OrderBy(p => p.Name).Select(p => new ProviderButton(p.Id, p.Name)).ToListAsync(ct))
            .AllowAnonymous();

        oidc.MapPost("/{id:guid}/sign-in", StartSignInAsync).AllowAnonymous().RequireRateLimiting(AuthEndpoints.SignInRateLimit);

        oidc.MapPost("/{id:guid}/connect", StartConnectAsync).RequireAuthorization(LydiusAuthentication.UserPolicy).RequireRateLimiting(AuthEndpoints.SignInRateLimit);

        oidc.MapGet("/callback", CallbackAsync).AllowAnonymous().RequireRateLimiting(AuthEndpoints.SignInRateLimit);

        var logins = api.MapGroup("/auth/external-logins").RequireAuthorization(LydiusAuthentication.UserPolicy);

        logins.MapGet("/", ListLoginsAsync);

        logins.MapDelete("/{providerId:guid}", DisconnectAsync);

        return api;
    }

    /// <summary>
    /// The URI providers send the browser back to: under <c>Lydius:PublicUrl</c> when set (behind a reverse proxy the
    /// API cannot see its public address), otherwise under the request's own origin.
    /// </summary>
    public static string RedirectUri(HttpRequest request, IConfiguration configuration) =>
        (Uri.TryCreate(configuration["Lydius:PublicUrl"], UriKind.Absolute, out var publicUrl)
            ? publicUrl.GetLeftPart(UriPartial.Path).TrimEnd('/')
            : $"{request.Scheme}://{request.Host}{request.PathBase}")
        + CallbackPath;

    private static Task<IResult> StartSignInAsync(Guid id, StartRequest? request, HttpContext context, OidcFlows flows, CancellationToken ct) =>
        flows.StartAsync(context, id, SafeReturnUrl(request?.ReturnUrl), link: null, ct);

    private static async Task<IResult> StartConnectAsync(Guid id, HttpContext context, OidcFlows flows, LydiusDbContext db, CancellationToken ct)
    {
        var userId = UserAccounts.GetUserId(context.User);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        if (await db.UserExternalLogins.AnyAsync(l => l.UserId == user.Id && l.ProviderId == id, ct))
        {
            return Results.Problem("Your account is already connected to this provider. Disconnect it first.", statusCode: StatusCodes.Status409Conflict);
        }

        return await flows.StartAsync(context, id, returnUrl: null, link: user, ct);
    }

    private static async Task<IResult> CallbackAsync(HttpContext context, OidcFlows flows, CancellationToken ct)
    {
        var flow = flows.Take(context);
        var query = context.Request.Query;
        string? error = null;
        if (flow is null || query["state"] != flow.State)
        {
            error = Errors.Expired;
        }
        else if (query["error"] == "access_denied")
        {
            error = Errors.Cancelled;
        }
        else if (query.ContainsKey("error") || string.IsNullOrEmpty(query["code"]))
        {
            flows.LogProviderError(query["error"].ToString(), query["error_description"].ToString());
            error = Errors.Failed;
        }

        if (error is not null)
        {
            return Results.LocalRedirect(ErrorPage(flow, error));
        }

        // Only paths inside the dashboard: return URLs were checked when the flow started.
        return Results.LocalRedirect(await flows.CompleteAsync(context, flow!, query["code"]!, ct));
    }

    private static async Task<List<ExternalLoginSummary>> ListLoginsAsync(HttpContext context, LydiusDbContext db, CancellationToken ct)
    {
        var id = UserAccounts.GetUserId(context.User);
        return await db.UserExternalLogins.AsNoTracking()
            .Where(l => l.UserId == id)
            .OrderBy(l => l.Provider!.Name)
            .Select(l => new ExternalLoginSummary(l.ProviderId, l.Provider!.Name, l.Email, l.CreatedAt, l.LastUsedAt))
            .ToListAsync(ct);
    }

    private static async Task<IResult> DisconnectAsync(Guid providerId, HttpContext context, LydiusDbContext db, CancellationToken ct)
    {
        var id = UserAccounts.GetUserId(context.User);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
        var login = user is null ? null : await db.UserExternalLogins.SingleOrDefaultAsync(l => l.UserId == user.Id && l.ProviderId == providerId, ct);
        if (login is null)
        {
            return Results.NotFound();
        }

        if (!await UserAccounts.HasOtherSignInAsync(db, user!, exceptProviderId: providerId, exceptPasskey: null, ct))
        {
            return Results.Problem(
                "This is the only way you can sign in. Set a password or add a passkey first.", statusCode: StatusCodes.Status409Conflict);
        }

        // As with a removed passkey, sessions this connection started end; this one gets a fresh cookie.
        db.UserExternalLogins.Remove(login);
        UserAccounts.RenewSecurityStamp(user!);
        await db.SaveChangesAsync(ct);
        await SessionValidator.SignInAsync(context, user!);
        return Results.NoContent();
    }

    internal static string ErrorPage(FlowState? flow, string error) =>
        flow?.LinkUserId is not null
            ? $"/account?oidcError={error}"
            : Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(
                "/sign-in", new Dictionary<string, string?> { ["oidcError"] = error, ["returnUrl"] = flow?.ReturnUrl });

    /// <summary>Only paths inside the dashboard, so the callback cannot be used to send people to another site.</summary>
    internal static string? SafeReturnUrl(string? returnUrl) =>
        returnUrl is { Length: > 1 and <= 2000 } url && url[0] == '/' && url[1] is not '/' and not '\\' && !url.Any(char.IsControl)
            ? url
            : null;
}

/// <summary>The flows' state cookie and the work of a callback.</summary>
internal sealed partial class OidcFlows(
    IDataProtectionProvider dataProtection,
    OidcClient client,
    OidcSecrets secrets,
    UserAccounts accounts,
    LydiusDbContext db,
    TimeProvider time,
    IConfiguration configuration,
    ILogger<OidcFlows> logger)
{
    private readonly ITimeLimitedDataProtector protector = dataProtection.CreateProtector("Lydius.Oidc.Flow").ToTimeLimitedDataProtector();

    public async Task<IResult> StartAsync(HttpContext context, Guid providerId, string? returnUrl, User? link, CancellationToken ct)
    {
        var provider = await db.OidcProviders.AsNoTracking().SingleOrDefaultAsync(p => p.Id == providerId && p.Enabled, ct);
        if (provider is null)
        {
            return Results.NotFound();
        }

        string url;
        var flow = new OidcSignIn.FlowState(
            provider.Id, OidcClient.RandomValue(), OidcClient.RandomValue(), OidcClient.RandomValue(), returnUrl, link?.Id, link?.SecurityStamp);
        try
        {
            var discovery = await client.GetConfigurationAsync(provider.Authority, ct);
            url = OidcClient.AuthorizationUrl(discovery, provider, OidcSignIn.RedirectUri(context.Request, configuration), flow.State, flow.Nonce, flow.CodeVerifier);
        }
        catch (OidcException ex)
        {
            LogProviderUnreachable(logger, provider.Name, ex.Message);
            return Results.Problem($"{provider.Name} cannot be reached right now. Try again later.", statusCode: StatusCodes.Status502BadGateway);
        }

        // Lax, unlike the session cookie: it must come along when the provider sends the browser back (a cross-site GET).
        context.Response.Cookies.Append(
            OidcSignIn.FlowCookieName,
            protector.Protect(JsonSerializer.Serialize(flow), OidcSignIn.FlowLifetime),
            CookieOptions(context));
        return Results.Ok(new OidcSignIn.StartResponse(url));
    }

    /// <summary>The flow saved by <see cref="StartAsync"/>, or null; the cookie goes either way, so a flow completes once.</summary>
    public OidcSignIn.FlowState? Take(HttpContext context)
    {
        var cookie = context.Request.Cookies[OidcSignIn.FlowCookieName];
        context.Response.Cookies.Delete(OidcSignIn.FlowCookieName, CookieOptions(context));
        if (cookie is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<OidcSignIn.FlowState>(protector.Unprotect(cookie));
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The flow cookie's options, for setting and deleting it alike. Secure whenever the request is (behind a proxy that
    /// ends TLS, the forwarded scheme), so the dashboard still works over plain http on localhost.
    /// </summary>
    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Secure = context.Request.IsHttps,
        Path = "/api/auth/oidc",
        MaxAge = OidcSignIn.FlowLifetime,
        IsEssential = true,
    };

    /// <summary>Redeems the code, then signs in or connects; returns where the browser goes next.</summary>
    public async Task<string> CompleteAsync(HttpContext context, OidcSignIn.FlowState flow, string code, CancellationToken ct)
    {
        var provider = await db.OidcProviders.AsNoTracking().SingleOrDefaultAsync(p => p.Id == flow.ProviderId && p.Enabled, ct);
        if (provider is null)
        {
            return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.Unavailable);
        }

        OidcIdentity identity;
        try
        {
            identity = await client.RedeemAsync(
                provider, secrets.Unprotect(provider.ProtectedClientSecret), code, OidcSignIn.RedirectUri(context.Request, configuration), flow.CodeVerifier, flow.Nonce, ct);
        }
        catch (Exception ex) when (ex is OidcException or HttpRequestException or System.Security.Cryptography.CryptographicException)
        {
            LogSignInFailed(logger, provider.Name, ex.Message);
            return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.Failed);
        }

        return flow.LinkUserId is { } userId
            ? await ConnectAsync(context, flow, provider, identity, userId, ct)
            : await SignInAsync(context, flow, provider, identity, ct);
    }

    public void LogProviderError(string error, string description) => LogProviderRefused(logger, error, description);

    private async Task<string> SignInAsync(HttpContext context, OidcSignIn.FlowState flow, OidcProvider provider, OidcIdentity identity, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var login = await db.UserExternalLogins.Include(l => l.User)
            .SingleOrDefaultAsync(l => l.ProviderId == provider.Id && l.Subject == identity.Subject, ct);
        User user;
        if (login is not null)
        {
            user = login.User!;
            login.Email = Truncate(identity.Email ?? identity.PreferredUserName, UserExternalLogin.MaxEmailLength);
            login.LastUsedAt = now;
        }
        else if (!provider.AutoCreateUsers)
        {
            return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.NotConnected);
        }
        else
        {
            var userName = UserName(identity);
            if (await accounts.NameTakenAsync(userName, ct))
            {
                // Never connected by name or email: the person signs in as that user and connects the provider themselves.
                return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.NameTaken);
            }

            user = accounts.NewExternalUser(userName, Truncate(identity.Name, UserAccounts.MaxDisplayNameLength));
            db.Users.Add(user);
            db.UserExternalLogins.Add(NewLogin(provider, identity, user.Id, now));
            LogUserCreated(logger, user.UserName, provider.Name);
        }

        user.LastSignInAt = now;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The same name, or the same provider account, was taken meanwhile.
            return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.NameTaken);
        }

        await SessionValidator.SignInAsync(context, user);
        return flow.ReturnUrl ?? "/";
    }

    private async Task<string> ConnectAsync(
        HttpContext context, OidcSignIn.FlowState flow, OidcProvider provider, OidcIdentity identity, Guid userId, CancellationToken ct)
    {
        // The user who asked, as they were then: a password change or sign-out everywhere since cancels the request.
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.SecurityStamp == flow.LinkSecurityStamp, ct);
        if (user is null)
        {
            return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.Expired);
        }

        var existing = await db.UserExternalLogins.AsNoTracking()
            .Where(l => l.ProviderId == provider.Id && (l.Subject == identity.Subject || l.UserId == user.Id))
            .Select(l => new { l.UserId, l.Subject })
            .ToListAsync(ct);
        if (existing.Any(l => l.Subject == identity.Subject && l.UserId != user.Id))
        {
            return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.ConnectedToOther);
        }

        if (existing.Count == 0)
        {
            db.UserExternalLogins.Add(NewLogin(provider, identity, user.Id, time.GetUtcNow()));
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.AlreadyConnected);
            }
        }
        else if (existing.All(l => l.Subject != identity.Subject))
        {
            // Connected to another account at the same provider.
            return OidcSignIn.ErrorPage(flow, OidcSignIn.Errors.AlreadyConnected);
        }

        // Also restores the session cookie, which may not have come along on the provider's redirect.
        await SessionValidator.SignInAsync(context, user);
        return "/account?oidcConnected=" + provider.Id;
    }

    private static UserExternalLogin NewLogin(OidcProvider provider, OidcIdentity identity, Guid userId, DateTimeOffset now) => new()
    {
        ProviderId = provider.Id,
        Subject = identity.Subject,
        UserId = userId,
        Email = Truncate(identity.Email ?? identity.PreferredUserName, UserExternalLogin.MaxEmailLength),
        CreatedAt = now,
        LastUsedAt = now,
    };

    /// <summary>
    /// The new user's name: the provider's <c>preferred_username</c>, else the email, else the display name, cut down to
    /// what Lydius allows in names; the provider's subject when nothing is left.
    /// </summary>
    internal static string UserName(OidcIdentity identity)
    {
        foreach (var candidate in new[] { identity.PreferredUserName, identity.Email, identity.Name })
        {
            var cleaned = new string((candidate ?? string.Empty).Trim().Replace(' ', '.')
                .Where(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-' or '@').ToArray());
            if (cleaned.Length > 0)
            {
                return cleaned.Length <= UserAccounts.MaxUserNameLength ? cleaned : cleaned[..UserAccounts.MaxUserNameLength];
            }
        }

        var hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(identity.Subject)));
        return $"user-{hash[..12]}";
    }

    private static string? Truncate(string? value, int length) => value is null || value.Length <= length ? value : value[..length];

    [LoggerMessage(Level = LogLevel.Warning, Message = "OpenID Connect provider {Provider} cannot be reached: {Reason}")]
    private static partial void LogProviderUnreachable(ILogger logger, string provider, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "OpenID Connect sign-in with {Provider} failed: {Reason}")]
    private static partial void LogSignInFailed(ILogger logger, string provider, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "An OpenID Connect provider answered with an error: {Error} {Description}")]
    private static partial void LogProviderRefused(ILogger logger, string error, string description);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created user {UserName} at their first sign-in with {Provider}")]
    private static partial void LogUserCreated(ILogger logger, string userName, string provider);
}
