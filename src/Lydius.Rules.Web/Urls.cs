namespace Lydius.Rules.Web;

/// <summary>What an attribute or <c>url()</c> value points to, as written (no base URL is known).</summary>
internal static class Urls
{
    /// <summary>
    /// An <c>http:</c> URL to a host other than this machine: its content can be read and changed on the way.
    /// <c>localhost</c>, <c>*.localhost</c>, <c>127.*</c>, <c>0.0.0.0</c> and <c>[::1]</c> are left out.
    /// </summary>
    public static bool IsCleartext(string? url)
    {
        if (url is null || !url.Trim().StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return true;
        }

        var host = uri.Host.ToLowerInvariant();
        return !(host is "localhost" or "0.0.0.0" or "[::1]" or "::1"
            || host.EndsWith(".localhost", StringComparison.Ordinal)
            || host.StartsWith("127.", StringComparison.Ordinal));
    }

    /// <summary>A URL to another origin, maybe: <c>http://</c>, <c>https://</c> or protocol-relative <c>//</c>.</summary>
    public static bool IsAbsolute(string? url) =>
        url?.Trim() is { } u
        && (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || u.StartsWith("//", StringComparison.Ordinal));

    /// <summary>The host of an absolute URL, lower case; null when there is none.</summary>
    public static string? Host(string url)
    {
        var u = url.Trim();
        if (u.StartsWith("//", StringComparison.Ordinal))
        {
            u = "https:" + u;
        }

        return Uri.TryCreate(u, UriKind.Absolute, out var uri) ? uri.Host.ToLowerInvariant() : null;
    }

    /// <summary>The space-separated tokens of a <c>rel</c> (or similar) value, lower case.</summary>
    public static HashSet<string> Tokens(string? value) =>
        (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(t => t.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal);
}
