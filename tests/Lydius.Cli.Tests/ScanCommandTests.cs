using System.CommandLine;
using System.Net;
using Lydius.Analyzers.Sca;
using Lydius.Cli.Server;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

public sealed class ScanCommandTests
{
    private static readonly string Server = "http://lydius.test";

    [Fact]
    public async Task Fails_the_gate_on_high_or_critical_findings_and_prints_them()
    {
        var (exitCode, output, _) = await RunAsync(InMemoryAdvisorySource.FromFixtures(), "scan", "--path", TestPaths.Fixture("sca", "nuget-app"), "--server", Server);

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        Assert.Contains("Found 4 dependencies (2 direct, 2 transitive) in 1 lockfile(s).", output, StringComparison.Ordinal);
        Assert.Contains("CRITICAL  GHSA-ghhp-997w-qr28  packages.lock.json", output, StringComparison.Ordinal);
        Assert.Contains("HIGH      GHSA-5crp-9r3c-p9vr  packages.lock.json", output, StringComparison.Ordinal);
        Assert.Contains("Newtonsoft.Json 12.0.3 is affected by GHSA-5crp-9r3c-p9vr", output, StringComparison.Ordinal);
        Assert.Contains("2 finding(s): 1 critical, 1 high.", output, StringComparison.Ordinal);
        Assert.Contains("Quality gate: FAILED (2 finding(s) at HIGH or above).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fail_on_threshold_is_configurable()
    {
        var (exitCode, output, _) = await RunAsync(
            InMemoryAdvisorySource.FromFixtures(), "scan", "--path", TestPaths.Fixture("sca", "nuget-app"), "--server", Server, "--fail-on", "Critical");

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        Assert.Contains("Quality gate: FAILED (1 finding(s) at CRITICAL or above).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Passes_when_no_advisory_matches()
    {
        var (exitCode, output, _) = await RunAsync(
            new InMemoryAdvisorySource([]), "scan", "--path", TestPaths.Fixture("sca", "npm-app"), "--server", Server);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("No vulnerable dependencies found.", output, StringComparison.Ordinal);
        Assert.Contains("Quality gate: PASSED.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_server_warns_that_dependencies_were_not_checked()
    {
        var source = InMemoryAdvisorySource.FromFixtures();

        var (exitCode, _, error) = await RunAsync(source, "scan", "--path", TestPaths.Fixture("sca", "npm-app"));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("5 dependencies were not checked for vulnerabilities: no server configured", error, StringComparison.Ordinal);
        Assert.Empty(source.Queries);
    }

    [Fact]
    public async Task Missing_directory_is_an_error()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        var (exitCode, _, error) = await RunAsync(new InMemoryAdvisorySource([]), "scan", "--path", missing);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("Directory not found", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "answered 500")]
    [InlineData(HttpStatusCode.NotFound, "answered 404")]
    public async Task Server_errors_exit_with_error_code(HttpStatusCode status, string expected)
    {
        var handler = new FakeHttpHandler().Map("/api/advisories/query", () => new HttpResponseMessage(status));
        var source = new ApiAdvisorySource(new HttpClient(handler) { BaseAddress = new Uri(Server + "/") });

        var (exitCode, _, error) = await RunAsync(source, "scan", "--path", TestPaths.Fixture("sca", "npm-app"), "--server", Server);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains(expected, error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unreachable_server_exits_with_error_code()
    {
        // Port 9 (discard) on localhost: nothing listens, so the connection is refused.
        var (exitCode, _, error) = await RunAsync(
            createSource: null, "scan", "--path", TestPaths.Fixture("sca", "npm-app"), "--server", "http://127.0.0.1:9");

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("Could not reach the Lydius server at http://127.0.0.1:9/", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Invalid_server_url_is_rejected()
    {
        var (exitCode, _, error) = await RunAsync(new InMemoryAdvisorySource([]), "scan", "--server", "not a url");

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("--server must be an absolute http(s) URL", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_arguments_exit_with_error_code_not_gate_failure()
    {
        var (exitCode, _, _) = await RunAsync(new InMemoryAdvisorySource([]), "scan", "--no-such-option");

        Assert.Equal(ExitCodes.Error, exitCode);
    }

    [Fact]
    public async Task Api_client_sends_the_expected_request()
    {
        string? body = null;
        var handler = new FakeHttpHandler().Map("/base/api/advisories/query", () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"matches":[]}""", System.Text.Encoding.UTF8, "application/json"),
        });
        var http = new HttpClient(new CapturingHandler(handler, b => body = b)) { BaseAddress = new Uri(Server + "/base/") };

        await new ApiAdvisorySource(http).QueryAsync(
            [new Core.Contracts.PackageVersion(Core.Dependencies.Ecosystem.Npm, "lodash", "4.17.20")], TestContext.Current.CancellationToken);

        Assert.Equal("""{"packages":[{"ecosystem":"npm","name":"lodash","version":"4.17.20"}]}""", body);
    }

    private static Task<(int ExitCode, string Output, string Error)> RunAsync(IAdvisorySource source, params string[] args) =>
        RunAsync(_ => source, args);

    private static async Task<(int ExitCode, string Output, string Error)> RunAsync(Func<Uri, IAdvisorySource>? createSource, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var configuration = new InvocationConfiguration { Output = output, Error = error };

        var exitCode = await LydiusCommandLine.InvokeAsync(args, configuration, createSource, TestContext.Current.CancellationToken);

        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class CapturingHandler(HttpMessageHandler inner, Action<string> capture) : DelegatingHandler(inner)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            capture(await request.Content!.ReadAsStringAsync(cancellationToken));
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
