using System.Text.Json;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Trivy.Tests;

public sealed class TrivyAnalyzerTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("lydius-trivy-").FullName;

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Fact]
    public async Task Reads_vulnerabilities_as_dependency_advisories()
    {
        var report = WriteReport("trivy-report.json", Image(
            "lydius:ci",
            Target("lydius:ci (debian 13.1)", "os-pkgs", "debian",
                Vulnerability("CVE-2025-0001", "libssl3", "3.0.1-1", "3.0.2-1", "CRITICAL", "openssl: buffer overflow", "https://avd.aquasec.com/nvd/cve-2025-0001")),
            Target("app/Lydius.Api.deps.json", "lang-pkgs", "dotnet-core",
                Vulnerability("CVE-2025-0002", "System.Text.Json", "9.0.0", "9.0.1", "HIGH", "System.Text.Json: denial of service", null))));

        var result = await ScanAsync(report);

        Assert.Empty(result.Problems);
        Assert.Equal([new TrivyReportRead("trivy-report.json", "lydius", 2)], result.Reports);
        Assert.Collection(
            result.Findings,
            f =>
            {
                Assert.Equal("CVE-2025-0001", f.RuleId);
                Assert.Equal(FindingKind.Sca, f.Kind);
                Assert.Equal(Severity.Critical, f.Severity);
                Assert.Equal(new SourceLocation("lydius"), f.Location);
                Assert.Equal("libssl3 3.0.1-1 is affected by CVE-2025-0001: openssl: buffer overflow. Fixed in 3.0.2-1.", f.Message);
                Assert.Equal(new Uri("https://avd.aquasec.com/nvd/cve-2025-0001"), f.HelpUri);
            },
            f =>
            {
                Assert.Equal("CVE-2025-0002", f.RuleId);
                Assert.Equal(Severity.High, f.Severity);
                Assert.Equal("lydius/app/Lydius.Api.deps.json", f.Location.FilePath);
                Assert.Equal(new Uri("https://osv.dev/vulnerability/CVE-2025-0002"), f.HelpUri);
            });
    }

    [Fact]
    public async Task Messages_name_the_package_and_versions_the_dashboard_reads_back()
    {
        var report = WriteReport("trivy-report.json", Image(
            "lydius:ci",
            Target("lydius:ci (debian 13.1)", "os-pkgs", "debian",
                Vulnerability("CVE-2025-0003", "zlib1g", "1:1.2.13", "1:1.3", "HIGH", "zlib: overflow", null),
                Vulnerability("CVE-2025-0003", "zlib1g", "1:1.2.12", "1:1.3", "HIGH", "zlib: overflow", null))));

        var finding = Assert.Single((await ScanAsync(report)).Findings);

        var package = Assert.Single(ScaFindingMessage.AffectedPackages(finding.Message).Select(p => p.Name).Distinct());
        Assert.Equal("zlib1g", package);
        Assert.Equal(["1:1.2.12", "1:1.2.13"], ScaFindingMessage.AffectedPackages(finding.Message).Select(p => p.Version));
    }

    [Fact]
    public async Task Fingerprints_leave_out_the_version_and_the_tag()
    {
        var before = await ScanAsync(WriteReport("a.json", Image(
            "ghcr.io/owner/lydius:edge",
            Target("x", "os-pkgs", "debian", Vulnerability("CVE-2025-0004", "curl", "8.0", "8.1", "HIGH", "curl", null)))));
        var after = await ScanAsync(WriteReport("b.json", Image(
            "lydius:ci",
            Target("y", "os-pkgs", "debian", Vulnerability("CVE-2025-0004", "curl", "8.0.5", "8.1", "HIGH", "curl", null)))));

        Assert.Equal(Assert.Single(before.Findings).Fingerprint, Assert.Single(after.Findings).Fingerprint);
    }

    [Fact]
    public async Task Tells_apart_images_and_packages()
    {
        var report = WriteReport("trivy-report.json", Image(
            "lydius:ci",
            Target("x", "os-pkgs", "debian",
                Vulnerability("CVE-2025-0005", "curl", "8.0", "8.1", "HIGH", "curl", null),
                Vulnerability("CVE-2025-0005", "libcurl4", "8.0", "8.1", "HIGH", "curl", null))));
        var worker = WriteReport("worker.json", Image(
            "lydius-worker:ci",
            Target("x", "os-pkgs", "debian", Vulnerability("CVE-2025-0005", "curl", "8.0", "8.1", "HIGH", "curl", null))));

        var findings = (await new TrivyAnalyzer([report, worker]).ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken)).Findings;

        Assert.Equal(3, findings.Count);
        Assert.Equal(3, findings.Select(f => f.Fingerprint).Distinct().Count());
    }

    [Fact]
    public async Task Counts_the_same_advisory_of_the_same_image_once_across_reports()
    {
        var vulnerability = Vulnerability("CVE-2025-0006", "curl", "8.0", "", "MEDIUM", null, null);
        var amd64 = WriteReport("amd64.json", Image("lydius:ci", Target("x", "os-pkgs", "debian", vulnerability)));
        var arm64 = WriteReport("arm64.json", Image("lydius:ci", Target("x", "os-pkgs", "debian", vulnerability)));

        var result = await new TrivyAnalyzer([amd64, arm64]).ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        var finding = Assert.Single(result.Findings);
        Assert.Equal(2, result.Reports.Count);
        Assert.Equal(Severity.Medium, finding.Severity);
        Assert.EndsWith("No fixed version is available.", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_image_without_vulnerabilities_has_no_results()
    {
        var report = WriteReport("trivy-report.json", new { SchemaVersion = 2, ArtifactName = "lydius:ci", ArtifactType = "container_image" });

        var result = await ScanAsync(report);

        Assert.Empty(result.Findings);
        Assert.Equal([new TrivyReportRead("trivy-report.json", "lydius", 0)], result.Reports);
    }

    [Theory]
    [InlineData("ghcr.io/owner/lydius:edge", "lydius")]
    [InlineData("ghcr.io/owner/lydius@sha256:abc", "lydius")]
    [InlineData("localhost:5000/lydius", "lydius")]
    [InlineData("lydius-worker:ci", "lydius-worker")]
    [InlineData("lydius", "lydius")]
    [InlineData("", "image")]
    public void Names_the_image_without_registry_tag_or_digest(string artifact, string expected) =>
        Assert.Equal(expected, TrivyAnalyzer.ImageName(artifact));

    [Theory]
    [InlineData("CRITICAL", Severity.Critical)]
    [InlineData("HIGH", Severity.High)]
    [InlineData("medium", Severity.Medium)]
    [InlineData("LOW", Severity.Low)]
    [InlineData("UNKNOWN", Severity.Low)]
    [InlineData(null, Severity.Low)]
    public void Maps_severities(string? trivy, Severity expected) => Assert.Equal(expected, TrivyAnalyzer.SeverityFor(trivy));

    [Theory]
    [InlineData("{ \"not\": \"trivy\" }")]
    [InlineData("[1, 2]")]
    [InlineData("not json")]
    public async Task Reports_files_that_are_not_trivy_reports(string content)
    {
        await File.WriteAllTextAsync(Path.Combine(root, "trivy-report.json"), content, TestContext.Current.CancellationToken);

        var result = await ScanAsync(Path.Combine(root, "trivy-report.json"));

        Assert.Empty(result.Findings);
        Assert.Empty(result.Reports);
        Assert.StartsWith("trivy-report.json: not ", Assert.Single(result.Problems), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reports_a_missing_file()
    {
        var result = await ScanAsync(Path.Combine(root, "missing.json"));

        Assert.Empty(result.Findings);
        Assert.Single(result.Problems);
    }

    private Task<TrivyResult> ScanAsync(string report) =>
        new TrivyAnalyzer([report]).ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

    private static object Image(string name, params object[] results) =>
        new { SchemaVersion = 2, ArtifactName = name, ArtifactType = "container_image", Results = results };

    private static object Target(string target, string @class, string type, params object[] vulnerabilities) =>
        new { Target = target, Class = @class, Type = type, Vulnerabilities = vulnerabilities };

    private static object Vulnerability(string id, string package, string installed, string fixedVersion, string severity, string? title, string? url) =>
        new { VulnerabilityID = id, PkgName = package, InstalledVersion = installed, FixedVersion = fixedVersion, Severity = severity, Title = title, PrimaryURL = url };

    private string WriteReport(string name, object report)
    {
        var path = Path.Combine(root, name);
        File.WriteAllText(path, JsonSerializer.Serialize(report));
        return path;
    }
}
