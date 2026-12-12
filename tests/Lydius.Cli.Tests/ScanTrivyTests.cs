using System.CommandLine;
using System.Text.Json;
using Lydius.Core.Findings;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> with Trivy reports (ADR 0065).</summary>
public sealed class ScanTrivyTests : IDisposable
{
    private const string Server = "https://lydius.test";

    private readonly FakeLydiusServer server = new();
    private readonly string repo = Directory.CreateTempSubdirectory("lydius-scan-trivy-").FullName;

    public void Dispose() => Directory.Delete(repo, recursive: true);

    [Fact]
    public async Task Uploads_the_vulnerabilities_of_the_reports_it_finds_as_advisories()
    {
        WriteReport("reports/trivy-report.json", "ghcr.io/o/lydius:edge", ("CVE-2025-1111", "libssl3", "CRITICAL"), ("CVE-2025-2222", "zlib1g", "HIGH"));

        var (exitCode, output, _) = await RunAsync(Scan());

        Assert.Equal(ExitCodes.Success, exitCode);
        var findings = Assert.Single(server.Uploads).Findings.Where(f => f.RuleId.StartsWith("CVE-", StringComparison.Ordinal)).ToList();
        Assert.Equal(
            [("CVE-2025-1111", Severity.Critical, "lydius"), ("CVE-2025-2222", Severity.High, "lydius")],
            findings.OrderBy(f => f.RuleId, StringComparer.Ordinal).Select(f => (f.RuleId, f.Severity, f.FilePath)));
        Assert.All(findings, f => Assert.Equal(FindingKind.Sca, f.Kind));
        Assert.Contains("Read 1 Trivy report(s): reports/trivy-report.json. 2 vulnerabilities in 1 image(s), 2 advisory finding(s).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reads_the_reports_named_and_honors_the_projects_rules()
    {
        WriteReport("out/lydius.json", "lydius:ci", ("CVE-2025-1111", "libssl3", "CRITICAL"));
        WriteReport("trivy-report.json", "lydius-worker:ci", ("CVE-2025-3333", "curl", "HIGH"));
        server.DisabledRules.Add("sca/vulnerable-dependency");

        var (_, output, error) = await RunAsync(Scan("--trivy", "out/*.json", "--trivy", "missing.json"));

        Assert.DoesNotContain(Assert.Single(server.Uploads).Findings, f => f.RuleId.StartsWith("CVE-", StringComparison.Ordinal));
        Assert.Contains("Read 1 Trivy report(s): out/lydius.json.", output, StringComparison.Ordinal);
        Assert.Contains("warning: --trivy missing.json matched no file.", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reads_no_report_with_no_trivy()
    {
        WriteReport("trivy-report.json", "lydius:ci", ("CVE-2025-1111", "libssl3", "CRITICAL"));

        var (_, output, _) = await RunAsync(Scan("--no-trivy"));

        Assert.DoesNotContain(Assert.Single(server.Uploads).Findings, f => f.RuleId.StartsWith("CVE-", StringComparison.Ordinal));
        Assert.DoesNotContain("Trivy report", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Warns_about_files_that_are_not_trivy_reports()
    {
        Write("trivy-report.json", "{}");

        var (exitCode, _, error) = await RunAsync(Scan());

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("warning: Trivy report trivy-report.json: not a Trivy report", error, StringComparison.Ordinal);
    }

    private void WriteReport(string path, string image, params (string Id, string Package, string Severity)[] vulnerabilities) =>
        Write(path, JsonSerializer.Serialize(new
        {
            SchemaVersion = 2,
            ArtifactName = image,
            ArtifactType = "container_image",
            Results = new[]
            {
                new
                {
                    Target = $"{image} (debian 13.1)",
                    Class = "os-pkgs",
                    Type = "debian",
                    Vulnerabilities = vulnerabilities.Select(v => new
                    {
                        VulnerabilityID = v.Id,
                        PkgName = v.Package,
                        InstalledVersion = "1.0",
                        FixedVersion = "1.1",
                        Severity = v.Severity,
                        Title = $"{v.Package}: {v.Id}",
                    }),
                },
            },
        }));

    private void Write(string relative, string content)
    {
        var path = Path.Combine(repo, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private string[] Scan(params string[] extra) =>
        ["scan", "--path", repo, "--server", Server, "--token", "lyd_test", "--branch", "main", "--commit", "abc1234", "--no-coverage", .. extra];

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var configuration = new InvocationConfiguration { Output = output, Error = error };
        var exitCode = await LydiusCommandLine.InvokeAsync(args, configuration, server.Environment(), TestContext.Current.CancellationToken);
        return (exitCode, output.ToString(), error.ToString());
    }
}
