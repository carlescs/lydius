using System.Text.RegularExpressions;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Analyzers.Trivy;

/// <summary>One Trivy report that was read.</summary>
/// <param name="Path">The report, relative to the repository root when inside it.</param>
/// <param name="Artifact">What Trivy scanned, as the findings name it (the image without registry tag or digest).</param>
/// <param name="Vulnerabilities">Vulnerabilities in the report.</param>
public sealed record TrivyReportRead(string Path, string Artifact, int Vulnerabilities);

/// <summary>The outcome of reading Trivy reports.</summary>
/// <param name="Problems">Reports that could not be read, and why, for warnings.</param>
public sealed record TrivyResult(IReadOnlyList<Finding> Findings, IReadOnlyList<TrivyReportRead> Reports, IReadOnlyList<string> Problems);

/// <summary>
/// Turns the reports Trivy wrote (<c>trivy image --format json</c>) into dependency advisories (ADR 0065): Lydius does not
/// run Trivy, the build does, over the images it built. Each (package, vulnerability) becomes an
/// <see cref="FindingKind.Sca"/> finding like the NuGet and npm ones, so it is counted, gated, dismissed and shown with
/// them. Its "file" is the scanned image (<c>lydius</c>), plus the file inside the image for language packages
/// (<c>lydius/app/Lydius.Api.deps.json</c>), because a vulnerable package of an image is in no file of the repository.
/// </summary>
/// <param name="reports">The reports, absolute paths.</param>
public sealed partial class TrivyAnalyzer(IReadOnlyList<string> reports) : IAnalyzer
{
    /// <summary>Report names looked for when no report is named.</summary>
    public static IReadOnlySet<string> WellKnownNames { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "trivy-report.json",
        "trivy-results.json",
    };

    private const int MaxSummaryLength = 300;
    private const int MaxPathLength = 1000;

    private readonly IReadOnlyList<string> reports = reports ?? throw new ArgumentNullException(nameof(reports));

    public string Id => "trivy";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct)).Findings;

    public async Task<TrivyResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);

        var findings = new Dictionary<string, Finding>(StringComparer.Ordinal);
        var read = new List<TrivyReportRead>();
        var problems = new List<string>();
        foreach (var report in reports)
        {
            ct.ThrowIfCancellationRequested();
            var shownPath = ShownPath(workspace, report);
            TrivyReport parsed;
            try
            {
                await using var stream = File.OpenRead(report);
                parsed = await TrivyReport.ReadAsync(stream, ct);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TrivyReportException)
            {
                problems.Add($"{shownPath}: {ex.Message}");
                continue;
            }

            var artifact = ArtifactLabel(parsed);
            var fromReport = FindingsOf(parsed, artifact, out var vulnerabilities);
            foreach (var finding in fromReport)
            {
                // The same image scanned on two architectures (or twice) reports the same advisory once.
                findings.TryAdd(finding.Fingerprint.Value, finding);
            }

            read.Add(new TrivyReportRead(shownPath, artifact, vulnerabilities));
        }

        return new TrivyResult(
            [.. findings.Values
                .OrderByDescending(f => f.Severity)
                .ThenBy(f => f.Location.FilePath, StringComparer.Ordinal)
                .ThenBy(f => f.RuleId, StringComparer.Ordinal)],
            read,
            problems);
    }

    /// <summary>The image a report is about, without registry, tag or digest (<c>ghcr.io/o/lydius:edge</c> → <c>lydius</c>).</summary>
    internal static string ImageName(string? artifactName)
    {
        var name = artifactName?.Trim() ?? string.Empty;
        var digest = name.IndexOf('@', StringComparison.Ordinal);
        if (digest >= 0)
        {
            name = name[..digest];
        }

        var slash = name.LastIndexOf('/');
        var colon = name.LastIndexOf(':');
        if (colon > slash)
        {
            name = name[..colon];
        }

        name = name[(slash + 1)..];
        return name.Length == 0 ? "image" : name;
    }

    internal static Severity SeverityFor(string? trivySeverity) => trivySeverity?.Trim().ToUpperInvariant() switch
    {
        "CRITICAL" => Severity.Critical,
        "HIGH" => Severity.High,
        "MEDIUM" => Severity.Medium,
        _ => Severity.Low,
    };

    private static string ArtifactLabel(TrivyReport report) =>
        report.ArtifactType is "filesystem" or "repository" ? string.Empty : ImageName(report.ArtifactName);

    private static List<Finding> FindingsOf(TrivyReport report, string artifact, out int vulnerabilityCount)
    {
        var rows = new List<(string Path, string Type, TrivyVulnerability Vulnerability)>();
        foreach (var target in report.Results)
        {
            var path = PathOf(artifact, target);
            rows.AddRange((target.Vulnerabilities ?? [])
                .Where(v => v is { VulnerabilityID.Length: > 0, PkgName.Length: > 0 })
                .Select(v => (path, target.Type?.Trim() ?? string.Empty, v!)));
        }

        vulnerabilityCount = rows.Count;
        return
        [.. rows
            .GroupBy(r => (r.Path, r.Type, Package: r.Vulnerability.PkgName!.Trim().ToLowerInvariant(), Id: r.Vulnerability.VulnerabilityID!.Trim()))
            .Select(group => ToFinding(group.Key.Path, group.Key.Type, [.. group.Select(r => r.Vulnerability)]))];
    }

    /// <summary>OS packages belong to the image; language packages to the file of the image that lists them.</summary>
    private static string PathOf(string artifact, TrivyTarget target)
    {
        var isOs = string.Equals(target.Class, "os-pkgs", StringComparison.OrdinalIgnoreCase);
        var file = target.Target?.Trim() ?? string.Empty;
        string path;
        if (isOs || file.Length == 0)
        {
            path = artifact;
        }
        else if (artifact.Length == 0)
        {
            path = file;
        }
        else
        {
            path = $"{artifact}/{file.TrimStart('/')}";
        }

        path = path.Length == 0 ? "image" : path;
        return path.Length > MaxPathLength ? path[..MaxPathLength] : path;
    }

    /// <param name="vulnerabilities">The installs of one package in one target with the same vulnerability (usually one).</param>
    internal static Finding ToFinding(string path, string packageType, IReadOnlyList<TrivyVulnerability> vulnerabilities)
    {
        var first = vulnerabilities[0];
        var id = first.VulnerabilityID!.Trim();
        var name = Whitespace().Replace(first.PkgName!.Trim(), "_");
        var versions = vulnerabilities
            .Select(v => v.InstalledVersion?.Trim())
            .Where(v => !string.IsNullOrEmpty(v))
            .Select(v => v!.Replace(", ", ",", StringComparison.Ordinal))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal)
            .DefaultIfEmpty("unknown");
        var fixedVersions = vulnerabilities
            .SelectMany(v => (v.FixedVersion ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
        var summary = SummaryOf(vulnerabilities.Select(v => v.Title).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t))
            ?? vulnerabilities.Select(v => v.Description).FirstOrDefault(d => !string.IsNullOrWhiteSpace(d)));
        var remedy = fixedVersions.Count > 0 ? $" Fixed in {string.Join(", ", fixedVersions)}." : " No fixed version is available.";

        return new Finding
        {
            RuleId = id,
            Kind = FindingKind.Sca,
            Severity = vulnerabilities.Max(v => SeverityFor(v.Severity)),
            Message = ScaFindingMessage.Format(name, versions, $"{id}{(summary.Length > 0 ? $": {summary}" : string.Empty)}.{remedy}"),
            Location = new SourceLocation(path),

            // Identity is vulnerability + image (+ file) + package, never the version: a rebuilt image with another
            // still-vulnerable version is the same issue, like the lockfile advisories.
            Fingerprint = Fingerprint.Compute(id, path, $"trivy:{packageType}:{name.ToLowerInvariant()}", snippet: null),
            HelpUri = HelpUriOf(first.PrimaryURL, id),
        };
    }

    /// <summary>The report's link when it is an http(s) one, else the OSV page of the id.</summary>
    private static Uri HelpUriOf(string? primaryUrl, string id) =>
        Uri.TryCreate(primaryUrl, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" && uri.AbsoluteUri.Length <= 2000
            ? uri
            : new Uri(RuleCatalog.AdvisoryHelpUri(id));

    /// <summary>One line of the title or the description's first sentence, shortened.</summary>
    private static string SummaryOf(string? text)
    {
        var line = Whitespace().Replace(text ?? string.Empty, " ").Trim();
        return line.Length > MaxSummaryLength ? line[..MaxSummaryLength].TrimEnd() + "…" : line.TrimEnd('.');
    }

    private static string ShownPath(Workspace workspace, string report)
    {
        var relative = workspace.GetRelativePath(Path.GetFullPath(report));
        return relative.StartsWith("../", StringComparison.Ordinal) ? report : relative;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
