using System.Buffers.Text;
using System.Text.Json;
using Lydius.Api.Auth;
using Lydius.Api.Settings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Users;

/// <summary>
/// Signing in with a passkey, and the signed-in user's own passkeys (ADR 0017). Each ceremony is two calls: one for
/// the options the browser passes to <c>navigator.credentials</c>, one with the browser's answer (the credential's
/// <c>toJSON()</c>).
/// </summary>
internal static partial class PasskeyEndpoints
{
    public sealed record AddPasskeyRequest(string? Name, JsonElement Credential);

    /// <summary>Whether this server offers passkeys (ADR 0054), for the sign-in and account pages.</summary>
    public sealed record PasskeyStatus(bool Enabled);

    public static IEndpointRouteBuilder MapPasskeyEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapGet("/passkey/status", async (LydiusDbContext db, CancellationToken ct) =>
            new PasskeyStatus(await ServerSettingsStore.PasskeysEnabledAsync(db, ct))).AllowAnonymous();

        // Options for a discoverable credential: the browser offers the passkeys it holds for this site, no user name needed.
        auth.MapPost("/passkey/options", SignInOptionsAsync).AllowAnonymous().AddEndpointFilter(RequirePasskeysEnabled); // Not rate limited: it checks nothing, and the sign-in page asks for options on every visit (autofill).

        auth.MapPost("/passkey/sign-in", SignInWithPasskeyAsync).AllowAnonymous().RequireRateLimiting(AuthEndpoints.SignInRateLimit).AddEndpointFilter(RequirePasskeysEnabled);

        var passkeys = auth.MapGroup("/passkeys").RequireAuthorization(LydiusAuthentication.UserPolicy);

        passkeys.MapGet("/", ListPasskeysAsync);

        // Listing and removing still work while passkeys are off (ADR 0054): people can clean up the ones they have.
        passkeys.MapPost("/options", RegistrationOptionsAsync).AddEndpointFilter(RequirePasskeysEnabled);

        passkeys.MapPost("/", AddPasskeyAsync).RequireRateLimiting(AuthEndpoints.SignInRateLimit).AddEndpointFilter(RequirePasskeysEnabled);

        passkeys.MapDelete("/{passkeyId}", DeletePasskeyAsync);

        return api;
    }

    /// <summary>What finishing a passkey ceremony needs.</summary>
    private sealed record CeremonyServices(
        HttpContext Context,
        IPasskeyHandler<User> Handler,
        PasskeyCeremonies Ceremonies,
        LydiusDbContext Db,
        TimeProvider Time,
        ILogger<PasskeyUserStore> Logger);

    /// <summary>Refuses passkey sign-in and registration while an admin has turned passkeys off (ADR 0054).</summary>
    private static async ValueTask<object?> RequirePasskeysEnabled(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var db = http.RequestServices.GetRequiredService<LydiusDbContext>();
        if (!await ServerSettingsStore.PasskeysEnabledAsync(db, http.RequestAborted))
        {
            return Results.Problem("Passkeys are turned off on this server.", statusCode: StatusCodes.Status403Forbidden);
        }

        return await next(context);
    }

    private static async Task<IResult> SignInOptionsAsync(HttpContext context, IPasskeyHandler<User> handler, PasskeyCeremonies ceremonies, IConfiguration configuration, ILogger<PasskeyUserStore> logger)
    {
        if (WrongOrigin(context, configuration, logger) is { } wrongOrigin)
        {
            return wrongOrigin;
        }

        var options = await handler.MakeRequestOptionsAsync(null, context);
        ceremonies.Begin(context, PasskeyCeremonies.SignIn, options.AssertionState);
        return Results.Text(options.RequestOptionsJson, "application/json");
    }

    private static async Task<IResult> SignInWithPasskeyAsync(JsonElement credential, [AsParameters] CeremonyServices services, CancellationToken ct)
    {
        var (context, handler, ceremonies, db, time, logger) = services;
        var state = ceremonies.Take(context, PasskeyCeremonies.SignIn);
        if (state is null)
        {
            return Expired();
        }

        var result = await handler.PerformAssertionAsync(new PasskeyAssertionContext
        {
            CredentialJson = credential.GetRawText(),
            AssertionState = state,
            HttpContext = context,
        });
        if (!result.Succeeded)
        {
            LogSignInFailed(logger, result.Failure.Message);
            return Results.Problem(
                "This passkey is not registered on this server, or it could not be verified.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var now = time.GetUtcNow();
        var verified = result.Passkey;
        var passkey = await db.UserPasskeys.SingleAsync(p => p.CredentialId == verified.CredentialId, ct);
        passkey.SignCount = verified.SignCount;
        passkey.IsBackedUp = verified.IsBackedUp;
        passkey.IsUserVerified = verified.IsUserVerified;
        passkey.LastUsedAt = now;
        var user = result.User;
        user.LastSignInAt = now;
        await db.SaveChangesAsync(ct);
        await SessionValidator.SignInAsync(context, user);
        return Results.Ok(UserAccounts.ToCurrentUser(user));
    }

    private static async Task<List<PasskeySummary>> ListPasskeysAsync(HttpContext context, LydiusDbContext db, CancellationToken ct)
    {
        var id = UserAccounts.GetUserId(context.User);
        return (await db.UserPasskeys.AsNoTracking().Where(p => p.UserId == id).OrderBy(p => p.CreatedAt).ToListAsync(ct))
            .Select(Passkeys.ToSummary)
            .ToList();
    }

    private static async Task<IResult> RegistrationOptionsAsync(HttpContext context, IPasskeyHandler<User> handler, PasskeyCeremonies ceremonies, LydiusDbContext db, IConfiguration configuration, ILogger<PasskeyUserStore> logger, CancellationToken ct)
    {
        if (WrongOrigin(context, configuration, logger) is { } wrongOrigin)
        {
            return wrongOrigin;
        }

        var id = UserAccounts.GetUserId(context.User);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        // The browser shows these names when it lists passkeys; the id ties a passkey to this account.
        var options = await handler.MakeCreationOptionsAsync(
            new PasskeyUserEntity { Id = user.Id.ToString(), Name = user.UserName, DisplayName = user.DisplayName ?? user.UserName },
            context);
        ceremonies.Begin(context, PasskeyCeremonies.Registration(user.Id), options.AttestationState);
        return Results.Text(options.CreationOptionsJson, "application/json");
    }

    private static async Task<IResult> AddPasskeyAsync(AddPasskeyRequest request, [AsParameters] CeremonyServices services, CancellationToken ct)
    {
        var (context, handler, ceremonies, db, time, logger) = services;
        var id = UserAccounts.GetUserId(context.User);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        var name = string.IsNullOrWhiteSpace(request.Name) ? "Passkey" : request.Name.Trim();
        if (name.Length > Passkeys.MaxNameLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = [$"At most {Passkeys.MaxNameLength} characters."] });
        }

        var state = ceremonies.Take(context, PasskeyCeremonies.Registration(user.Id));
        if (state is null || request.Credential.ValueKind != JsonValueKind.Object)
        {
            return Expired();
        }

        if (await db.UserPasskeys.CountAsync(p => p.UserId == user.Id, ct) >= Passkeys.MaxPerUser)
        {
            return Results.Problem($"An account can have at most {Passkeys.MaxPerUser} passkeys. Remove one first.", statusCode: StatusCodes.Status409Conflict);
        }

        var result = await handler.PerformAttestationAsync(new PasskeyAttestationContext
        {
            CredentialJson = request.Credential.GetRawText(),
            AttestationState = state,
            HttpContext = context,
        });
        if (!result.Succeeded || result.UserEntity.Id != user.Id.ToString())
        {
            LogRegistrationFailed(logger, result.Failure?.Message ?? "the passkey was made for another account");
            return Results.Problem("The passkey could not be verified. Try again.", statusCode: StatusCodes.Status400BadRequest);
        }

        var info = result.Passkey;
        var passkey = new UserPasskey
        {
            CredentialId = info.CredentialId,
            UserId = user.Id,
            Name = name,
            PublicKey = info.PublicKey,
            SignCount = info.SignCount,
            Transports = info.Transports ?? [],
            IsUserVerified = info.IsUserVerified,
            IsBackupEligible = info.IsBackupEligible,
            IsBackedUp = info.IsBackedUp,
            AttestationObject = info.AttestationObject,
            ClientDataJson = info.ClientDataJson,
            CreatedAt = time.GetUtcNow(),
        };
        db.UserPasskeys.Add(passkey);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The handler refuses known ids; this is a registration racing another one with the same credential.
            return Results.Problem("This passkey is already registered.", statusCode: StatusCodes.Status409Conflict);
        }

        return Results.Created($"/api/auth/passkeys/{Base64Url.EncodeToString(passkey.CredentialId)}", Passkeys.ToSummary(passkey));
    }

    private static async Task<IResult> DeletePasskeyAsync(string passkeyId, HttpContext context, LydiusDbContext db, CancellationToken ct)
    {
        var id = UserAccounts.GetUserId(context.User);
        var credentialId = TryDecode(passkeyId);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
        var passkey = credentialId is null || user is null
            ? null
            : await db.UserPasskeys.SingleOrDefaultAsync(p => p.UserId == user.Id && p.CredentialId == credentialId, ct);
        if (passkey is null)
        {
            return Results.NotFound();
        }

        // While passkeys are off (ADR 0054) this one signs nobody in, so removing it cannot lock anyone out.
        if (await ServerSettingsStore.PasskeysEnabledAsync(db, ct)
            && !await UserAccounts.HasOtherSignInAsync(db, user!, exceptProviderId: null, exceptPasskey: passkey.CredentialId, ct))
        {
            return Results.Problem(
                "This passkey is the only way you can sign in. Set a password or add another passkey first.", statusCode: StatusCodes.Status409Conflict);
        }

        // A removed passkey may be on a lost device: end the sessions it could have started. This one gets a fresh cookie.
        db.UserPasskeys.Remove(passkey);
        UserAccounts.RenewSecurityStamp(user!);
        await db.SaveChangesAsync(ct);
        await SessionValidator.SignInAsync(context, user!);
        return Results.NoContent();
    }

    /// <summary>
    /// Refuses to start a ceremony the browser would reject or the server could not verify: the page's origin (which
    /// browsers send with every POST) is not the one passkeys are made for. This happens behind a reverse proxy that
    /// does not pass on the public host or scheme, so the answer says which setting fixes it.
    /// </summary>
    private static IResult? WrongOrigin(HttpContext context, IConfiguration configuration, ILogger logger)
    {
        var origin = context.Request.Headers.Origin.ToString();
        var expected = Passkeys.ExpectedOrigin(context.Request, configuration);
        if (origin.Length == 0 || string.Equals(origin, expected, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        LogWrongOrigin(logger, origin, expected);
        return Results.Problem(
            $"Passkeys on this server are set up for {expected}, but this page is {origin}. "
            + $"An admin must set Lydius:PublicUrl to {origin}: behind a reverse proxy the API cannot see its public address.",
            statusCode: StatusCodes.Status409Conflict);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message =
        "A passkey request came from {Origin}, but passkeys are set up for {Expected}. Set Lydius:PublicUrl to the dashboard's public address.")]
    private static partial void LogWrongOrigin(ILogger logger, string origin, string expected);

    [LoggerMessage(Level = LogLevel.Information, Message = "Passkey sign-in failed: {Reason}")]
    private static partial void LogSignInFailed(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Passkey registration failed: {Reason}")]
    private static partial void LogRegistrationFailed(ILogger logger, string reason);

    private static IResult Expired() =>
        Results.Problem("The passkey request expired or was already used. Try again.", statusCode: StatusCodes.Status400BadRequest);

    private static byte[]? TryDecode(string value)
    {
        try
        {
            return Base64Url.DecodeFromChars(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
