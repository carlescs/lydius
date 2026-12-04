namespace Lydius.Api.Notifications;

/// <summary>
/// Which push services the server posts to (ADR 0028). The endpoint of a subscription comes from the browser, so
/// without a list a signed-in user could make the server send requests to any address, internal ones included.
/// The default covers the browsers' own services: Google (Chrome, Edge on Android, Samsung Internet, Opera, Brave),
/// Mozilla (Firefox), Apple (Safari) and Microsoft (Edge on Windows). <c>Lydius:WebPush:AllowedHosts</c> replaces it.
/// </summary>
internal sealed class PushServiceHosts(IConfiguration configuration)
{
    public static readonly IReadOnlyList<string> Defaults =
    [
        "fcm.googleapis.com",
        "android.googleapis.com",
        "push.services.mozilla.com",
        "push.apple.com",
        "notify.windows.com",
    ];

    private readonly string[] hosts = configuration.GetSection("Lydius:WebPush:AllowedHosts").Get<string[]>() is { Length: > 0 } configured
        ? [.. configured.Select(h => h.Trim().TrimStart('.').ToLowerInvariant()).Where(h => h.Length > 0)]
        : [.. Defaults];

    /// <summary>An HTTPS URL on the default port whose host is one of the hosts or a subdomain of one.</summary>
    public bool IsAllowed(string? endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && string.IsNullOrEmpty(uri.UserInfo)
        && hosts.Any(h => uri.IdnHost.Equals(h, StringComparison.OrdinalIgnoreCase)
            || uri.IdnHost.EndsWith("." + h, StringComparison.OrdinalIgnoreCase));
}
