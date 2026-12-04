using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lydius.Data.Entities;

namespace Lydius.Api.Notifications;

/// <summary>What a push service said about one message.</summary>
internal enum PushResult
{
    Delivered,

    /// <summary>The subscription no longer exists (the user turned notifications off or uninstalled the browser): forget it.</summary>
    Gone,

    Failed,
}

/// <summary>
/// The notification as the dashboard's service worker shows it. Angular's worker reads the <c>notification</c>
/// member and, when the notification is clicked, opens <see cref="Url"/> (or focuses a window and goes there).
/// </summary>
internal sealed record PushMessage(string Title, string Body, string Url, string? Tag = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public byte[] ToJson()
    {
        var payload = new
        {
            notification = new
            {
                title = Title,
                body = Body,
                icon = "/icon-192.png",
                tag = Tag,
                renotify = Tag is not null,
                data = new
                {
                    url = Url,
                    onActionClick = new { @default = new { operation = "navigateLastFocusedOrOpen", url = Url } },
                },
            },
        };
        return JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
    }
}

/// <summary>Encrypts a message for one subscription and posts it to the subscription's push service (ADR 0028).</summary>
internal sealed partial class WebPushSender(IHttpClientFactory httpClients, PushServiceHosts hosts, TimeProvider time, ILogger<WebPushSender> logger)
{
    public const string HttpClientName = "web-push";

    /// <summary>How long a push service keeps a message for a device that is offline. A gate result older than a day is old news.</summary>
    private static readonly TimeSpan TimeToLive = TimeSpan.FromHours(24);

    public async Task<PushResult> SendAsync(PushSubscription subscription, PushMessage message, WebPushKeyPair key, string subject, CancellationToken ct)
    {
        if (!hosts.IsAllowed(subscription.Endpoint))
        {
            // Saved before the allowed hosts changed.
            LogNotAllowed(logger, subscription.Id);
            return PushResult.Failed;
        }

        byte[] body;
        try
        {
            body = WebPushCrypto.Encrypt(message.ToJson(), Base64Url.DecodeFromChars(subscription.P256dh), Base64Url.DecodeFromChars(subscription.Auth));
        }
        catch (Exception ex) when (ex is FormatException or System.Security.Cryptography.CryptographicException or ArgumentException)
        {
            LogBadKeys(logger, subscription.Id, ex.Message);
            return PushResult.Gone;
        }

        var endpoint = new Uri(subscription.Endpoint);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = new ByteArrayContent(body) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content.Headers.ContentEncoding.Add("aes128gcm");
        request.Headers.TryAddWithoutValidation("Authorization", WebPushCrypto.VapidAuthorization(endpoint, subject, key, time.GetUtcNow(), TimeSpan.FromHours(12)));
        request.Headers.Add("TTL", ((int)TimeToLive.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture));
        request.Headers.Add("Urgency", "high");

        try
        {
            using var response = await httpClients.CreateClient(HttpClientName).SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                return PushResult.Delivered;
            }

            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                return PushResult.Gone;
            }

            LogRejected(logger, subscription.Id, (int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
            return PushResult.Failed;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            LogUnreachable(logger, subscription.Id, ex.Message);
            return PushResult.Failed;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Push subscription {Id} is on a push service that is not allowed (Lydius:WebPush:AllowedHosts); not sent.")]
    private static partial void LogNotAllowed(ILogger logger, Guid id);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Push subscription {Id} has unusable keys and is removed: {Reason}")]
    private static partial void LogBadKeys(ILogger logger, Guid id, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The push service rejected a message for subscription {Id} with {Status}: {Body}")]
    private static partial void LogRejected(ILogger logger, Guid id, int status, string body);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The push service for subscription {Id} could not be reached: {Reason}")]
    private static partial void LogUnreachable(ILogger logger, Guid id, string reason);
}
