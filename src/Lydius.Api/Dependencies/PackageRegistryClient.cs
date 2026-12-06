using System.Net;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Lydius.Core.Dependencies;
using Lydius.Data.Entities;
using Microsoft.Extensions.Options;
using NuGet.Versioning;

namespace Lydius.Api.Dependencies;

internal readonly record struct PackageLookupResult(string? Description, bool Retryable)
{
    public static PackageLookupResult Resolved(string? description) => new(description, Retryable: false);

    public static PackageLookupResult TransientFailure() => new(null, Retryable: true);
}

/// <summary>
/// Fetches package descriptions from public npm and NuGet package registries.
/// Uses version-specific endpoints (<c>/{pkg}/{version}</c> on npm, <c>/{id}/{ver}/{id}.nuspec</c> on NuGet)
/// so responses are a few kilobytes instead of multi-megabyte full package manifests.
/// </summary>
internal sealed partial class PackageRegistryClient(
    IHttpClientFactory httpClients,
    IOptions<PackageMetadataOptions> options,
    ILogger<PackageRegistryClient> logger)
{
    public const string HttpClientName = "package-registry";

    private const string DefaultNuGetPlaceholder = "Package Description";

    public async Task<PackageLookupResult> FetchDescriptionAsync(
        Ecosystem ecosystem,
        string name,
        string version,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(version))
        {
            return PackageLookupResult.Resolved(null);
        }

        Uri url;
        try
        {
            url = BuildUrl(ecosystem, name, version);
        }
        catch (UriFormatException)
        {
            return PackageLookupResult.Resolved(null);
        }

        var client = httpClients.CreateClient(HttpClientName);
        try
        {
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone or HttpStatusCode.BadRequest)
            {
                return PackageLookupResult.Resolved(null);
            }

            if ((int)response.StatusCode == 429 || (int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.RequestTimeout)
            {
                return PackageLookupResult.TransientFailure();
            }

            if (!response.IsSuccessStatusCode)
            {
                return PackageLookupResult.Resolved(null);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var description = ecosystem switch
            {
                Ecosystem.Npm => await ParseNpmDescriptionAsync(stream, ct),
                Ecosystem.NuGet => await ParseNuGetDescriptionAsync(stream, ct),
                _ => null,
            };
            return PackageLookupResult.Resolved(description);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or XmlException)
        {
            LogLookupFailed(logger, ecosystem, name, version, ex.Message);
            return ex is JsonException or XmlException
                ? PackageLookupResult.Resolved(null)
                : PackageLookupResult.TransientFailure();
        }
    }

    internal Uri BuildUrl(Ecosystem ecosystem, string name, string version)
    {
        var opts = options.Value;
        return ecosystem switch
        {
            Ecosystem.Npm => BuildNpmUrl(opts.NpmRegistryUrl, name, version),
            Ecosystem.NuGet => BuildNuGetUrl(opts.NuGetFlatContainerUrl, name, version),
            _ => throw new ArgumentOutOfRangeException(nameof(ecosystem), ecosystem, null),
        };
    }

    private static Uri BuildNpmUrl(Uri baseUrl, string name, string version)
    {
        var trimmedName = name.Trim();
        var escapedName = trimmedName.StartsWith('@')
            ? "@" + Uri.EscapeDataString(trimmedName[1..])
            : Uri.EscapeDataString(trimmedName);
        var escapedVersion = Uri.EscapeDataString(version.Trim());
        return new Uri(EnsureTrailingSlash(baseUrl), $"{escapedName}/{escapedVersion}");
    }

    private static Uri BuildNuGetUrl(Uri baseUrl, string name, string version)
    {
        var id = name.Trim().ToLowerInvariant();
        var ver = NuGetVersion.TryParse(version.Trim(), out var parsed)
            ? parsed.ToNormalizedString().ToLowerInvariant()
            : version.Trim().ToLowerInvariant();
        var escapedId = Uri.EscapeDataString(id);
        var escapedVer = Uri.EscapeDataString(ver);
        return new Uri(EnsureTrailingSlash(baseUrl), $"{escapedId}/{escapedVer}/{escapedId}.nuspec");
    }

    private static Uri EnsureTrailingSlash(Uri uri) =>
        uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");

    private static async Task<string?> ParseNpmDescriptionAsync(Stream stream, CancellationToken ct)
    {
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return doc.RootElement.TryGetProperty("description", out var desc) && desc.ValueKind == JsonValueKind.String
            ? NormalizeDescription(desc.GetString())
            : null;
    }

    private static async Task<string?> ParseNuGetDescriptionAsync(Stream stream, CancellationToken ct)
    {
        var settings = new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            IgnoreComments = true,
        };
        using var reader = XmlReader.Create(stream, settings);
        var doc = await XDocument.LoadAsync(reader, LoadOptions.None, ct);
        var metadata = doc.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata");
        var raw = metadata?.Elements().FirstOrDefault(e => e.Name.LocalName == "description")?.Value;
        var normalized = NormalizeDescription(raw);
        return string.Equals(normalized, DefaultNuGetPlaceholder, StringComparison.OrdinalIgnoreCase)
            ? null
            : normalized;
    }

    internal static string? NormalizeDescription(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var sb = new StringBuilder(Math.Min(raw.Length, PackageMetadata.MaxDescriptionLength));
        var pendingSpace = false;
        foreach (var ch in raw)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (sb.Length > 0)
                {
                    pendingSpace = true;
                }

                continue;
            }

            if (pendingSpace)
            {
                if (sb.Length >= PackageMetadata.MaxDescriptionLength - 1)
                {
                    break;
                }

                sb.Append(' ');
                pendingSpace = false;
            }

            if (sb.Length >= PackageMetadata.MaxDescriptionLength)
            {
                break;
            }

            sb.Append(ch);
        }

        if (sb.Length == 0)
        {
            return null;
        }

        if (sb.Length > PackageMetadata.MaxDescriptionLength)
        {
            sb.Length = PackageMetadata.MaxDescriptionLength - 1;
            sb.Append('…');
        }
        else if (sb.Length == PackageMetadata.MaxDescriptionLength && pendingSpace)
        {
            sb[PackageMetadata.MaxDescriptionLength - 1] = '…';
        }

        return sb.ToString();
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Package metadata lookup failed for {Ecosystem} {Name}@{Version}: {Error}")]
    private static partial void LogLookupFailed(ILogger logger, Ecosystem ecosystem, string name, string version, string error);
}
