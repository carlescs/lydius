using System.Buffers.Text;
using Lydius.Api.Auth;
using Lydius.Api.Endpoints;
using Lydius.Api.Users;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Notifications;

/// <summary>
/// The signed-in user's devices for push notifications, under <c>/api/auth/push</c> (ADR 0028). The dashboard
/// subscribes the browser with the server's public key, then registers the subscription here.
/// </summary>
internal static class NotificationEndpoints
{
    public const int MaxNameLength = 200;
    public const int MaxPerUser = 20;

    public sealed record PublicKeyResponse(string PublicKey);

    public sealed record SubscriptionKeys(string? P256dh, string? Auth);

    /// <summary>The browser's <c>PushSubscription.toJSON()</c>, and a name for the device.</summary>
    public sealed record AddSubscriptionRequest(string? Endpoint, SubscriptionKeys? Keys, string? Name);

    public sealed record SubscriptionSummary(Guid Id, string Name, string Endpoint, DateTimeOffset CreatedAt, DateTimeOffset? LastSentAt);

    public sealed record TestResponse(int Devices, int Delivered);

    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder api)
    {
        var push = api.MapGroup("/auth/push").RequireAuthorization(LydiusAuthentication.UserPolicy);

        push.MapGet("/key", async (WebPushKeys keys, CancellationToken ct) =>
            new PublicKeyResponse(Base64Url.EncodeToString((await keys.GetAsync(ct)).PublicKey)));

        push.MapGet("/subscriptions", async (HttpContext context, LydiusDbContext db, CancellationToken ct) =>
        {
            var id = UserAccounts.GetUserId(context.User);
            return (await db.PushSubscriptions.AsNoTracking().Where(s => s.UserId == id).OrderBy(s => s.CreatedAt).ToListAsync(ct))
                .Select(ToSummary)
                .ToList();
        });

        push.MapPost("/subscriptions", async (
            AddSubscriptionRequest request, HttpContext context, LydiusDbContext db, PushServiceHosts hosts, TimeProvider time, CancellationToken ct) =>
        {
            var userId = UserAccounts.GetUserId(context.User);
            if (userId is null || !await db.Users.AnyAsync(u => u.Id == userId, ct))
            {
                return Results.Unauthorized();
            }

            var errors = Validate(request, hosts);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var endpoint = request.Endpoint!.Trim();
            var name = string.IsNullOrWhiteSpace(request.Name) ? "Browser" : request.Name.Trim();

            // The endpoint identifies the browser. Registered again (a new key, or another user signed in on it):
            // it now belongs to whoever registered it last, so a shared device does not keep notifying its previous user.
            var subscription = await db.PushSubscriptions.SingleOrDefaultAsync(s => s.Endpoint == endpoint, ct);
            var created = subscription is null;
            if (subscription is null)
            {
                if (await db.PushSubscriptions.CountAsync(s => s.UserId == userId, ct) >= MaxPerUser)
                {
                    return Results.Problem($"At most {MaxPerUser} devices can receive notifications. Remove one first.", statusCode: StatusCodes.Status409Conflict);
                }

                subscription = new PushSubscription
                {
                    Id = Guid.CreateVersion7(),
                    Endpoint = endpoint,
                    P256dh = string.Empty,
                    Auth = string.Empty,
                    Name = name,
                    CreatedAt = time.GetUtcNow(),
                };
                db.PushSubscriptions.Add(subscription);
            }

            subscription.UserId = userId.Value;
            subscription.P256dh = request.Keys!.P256dh!.Trim();
            subscription.Auth = request.Keys.Auth!.Trim();
            subscription.Name = name;
            await db.SaveChangesAsync(ct);

            var summary = ToSummary(subscription);
            return created ? Results.Created($"/api/auth/push/subscriptions/{subscription.Id}", summary) : Results.Ok(summary);
        });

        push.MapDelete("/subscriptions/{id:guid}", async (Guid id, HttpContext context, LydiusDbContext db, CancellationToken ct) =>
        {
            var userId = UserAccounts.GetUserId(context.User);
            var deleted = await db.PushSubscriptions.Where(s => s.Id == id && s.UserId == userId).ExecuteDeleteAsync(ct);
            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        });

        push.MapPost("/test", async (HttpContext context, LydiusDbContext db, PushNotifier notifier, IConfiguration configuration, CancellationToken ct) =>
        {
            var userId = UserAccounts.GetUserId(context.User);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var devices = await db.PushSubscriptions.CountAsync(s => s.UserId == userId, ct);
            var delivered = await notifier.SendTestAsync(userId.Value, AnalysisEndpoints.DashboardUrl(context.Request, configuration), ct);
            return Results.Ok(new TestResponse(devices, delivered));
        });

        return api;
    }

    private static SubscriptionSummary ToSummary(PushSubscription s) => new(s.Id, s.Name, s.Endpoint, s.CreatedAt, s.LastSentAt);

    private static Dictionary<string, string[]> Validate(AddSubscriptionRequest request, PushServiceHosts hosts)
    {
        var errors = new Dictionary<string, string[]>();
        var endpoint = request.Endpoint?.Trim();
        if (string.IsNullOrEmpty(endpoint) || endpoint.Length > 2000 || !hosts.IsAllowed(endpoint))
        {
            errors["endpoint"] = ["This browser's push service is not allowed on this server (Lydius:WebPush:AllowedHosts)."];
        }

        if (!TryDecode(request.Keys?.P256dh, out var p256dh) || !WebPushCrypto.IsValidPublicKey(p256dh))
        {
            errors["keys.p256dh"] = ["A P-256 public key (base64url) is required."];
        }

        if (!TryDecode(request.Keys?.Auth, out var auth) || auth.Length != 16)
        {
            errors["keys.auth"] = ["A 16-byte authentication secret (base64url) is required."];
        }

        if (request.Name is not null && request.Name.Trim().Length > MaxNameLength)
        {
            errors["name"] = [$"At most {MaxNameLength} characters."];
        }

        return errors;
    }

    private static bool TryDecode(string? value, out byte[] bytes)
    {
        bytes = [];
        if (string.IsNullOrWhiteSpace(value) || value.Length > 100)
        {
            return false;
        }

        try
        {
            bytes = Base64Url.DecodeFromChars(value.Trim());
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
