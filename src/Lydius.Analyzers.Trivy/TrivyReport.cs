using System.Text.Json;

namespace Lydius.Analyzers.Trivy;

/// <summary>
/// A Trivy report as <c>trivy image --format json</c> (or <c>trivy fs</c>, <c>trivy repo</c>) writes it: the artifact that
/// was scanned and, per target (the OS packages, each language's lockfile or manifest), the vulnerabilities found.
/// </summary>
internal sealed record TrivyReport(string? ArtifactName, string? ArtifactType, IReadOnlyList<TrivyTarget> Results)
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Reads a report; throws <see cref="TrivyReportException"/> when the content is not one.</summary>
    public static async Task<TrivyReport> ReadAsync(Stream stream, CancellationToken ct)
    {
        JsonDocument document;
        try
        {
            document = await JsonDocument.ParseAsync(stream, new JsonDocumentOptions { MaxDepth = 64 }, ct);
        }
        catch (JsonException ex)
        {
            throw new TrivyReportException($"not valid JSON ({ex.Message})", ex);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !(root.TryGetProperty("SchemaVersion", out _) || root.TryGetProperty(nameof(ArtifactName), out _) || root.TryGetProperty(nameof(Results), out _)))
            {
                throw NotAReport();
            }

            try
            {
                var report = root.Deserialize<RawReport>(Json) ?? throw NotAReport();
                return new TrivyReport(report.ArtifactName, report.ArtifactType, [.. (report.Results ?? []).Where(r => r is not null).Select(r => r!)]);
            }
            catch (JsonException ex)
            {
                throw new TrivyReportException($"not a Trivy report ({ex.Message})", ex);
            }
        }
    }

    private static TrivyReportException NotAReport() =>
        new("not a Trivy report: write it with `trivy image --format json --output <file> <image>`.");

    private sealed record RawReport(string? ArtifactName, string? ArtifactType, List<TrivyTarget?>? Results);
}

/// <summary>The vulnerabilities Trivy found in one target of the artifact.</summary>
/// <param name="Target">What was scanned: the OS (<c>lydius:ci (debian 13.1)</c>) or a file in the image (<c>app/Lydius.Api.deps.json</c>).</param>
/// <param name="Class"><c>os-pkgs</c> or <c>lang-pkgs</c>.</param>
/// <param name="Type">The package manager or language: <c>debian</c>, <c>alpine</c>, <c>dotnet-core</c>, <c>npm</c>, …</param>
internal sealed record TrivyTarget(string? Target, string? Class, string? Type, List<TrivyVulnerability?>? Vulnerabilities);

/// <param name="VulnerabilityID">Usually a CVE id.</param>
/// <param name="FixedVersion">The versions with the fix, comma separated; empty when there is none.</param>
/// <param name="Severity"><c>CRITICAL</c>, <c>HIGH</c>, <c>MEDIUM</c>, <c>LOW</c> or <c>UNKNOWN</c>.</param>
/// <param name="PrimaryURL">The advisory's page.</param>
internal sealed record TrivyVulnerability(
    string? VulnerabilityID,
    string? PkgName,
    string? InstalledVersion,
    string? FixedVersion,
    string? Severity,
    string? Title,
    string? Description,
    string? PrimaryURL);

/// <summary>The file is not a Trivy report.</summary>
public sealed class TrivyReportException : Exception
{
    public TrivyReportException()
    {
    }

    public TrivyReportException(string message)
        : base(message)
    {
    }

    public TrivyReportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
