extern alias cli;

using System.CommandLine;
using cli::Lydius.Cli;
using cli::Lydius.Cli.Server;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.EndToEnd.Tests;

/// <summary>`lydius scan` → API → PostgreSQL → gate → exit code, across commits and branches.</summary>
public sealed class ScanToGateTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>, IDisposable
{
    private readonly string workspace = Directory.CreateTempSubdirectory("lydius-e2e-").FullName;

    [Fact]
    public async Task Baseline_then_new_issue_then_pull_request_that_fixes_it()
    {
        var (projectId, token) = await server.CreateProjectAsync();

        // 1. First scan of main: lodash 4.17.20 (GHSA-35jh-r3h4-6jhm, high) becomes the baseline.
        CopyFixture("npm-app", "web");
        var first = await ScanAsync(token, "main", "1111111");
        Assert.Equal(ExitCodes.Success, first.ExitCode);
        Assert.Contains("No baseline yet", first.Output, StringComparison.Ordinal);

        // 2. A commit adds a .NET project with vulnerable packages: two new issues fail the gate.
        CopyFixture("nuget-app", "api");
        var second = await ScanAsync(token, "main", "2222222");
        Assert.Equal(ExitCodes.GateFailed, second.ExitCode);
        Assert.Contains("NEW  CRITICAL  GHSA-ghhp-997w-qr28  api/packages.lock.json", second.Output, StringComparison.Ordinal);
        Assert.Contains("NEW  HIGH      GHSA-5crp-9r3c-p9vr  api/packages.lock.json", second.Output, StringComparison.Ordinal);
        Assert.Contains("Compared with main @ 1111111: 2 new, 1 existing, 0 fixed.", second.Output, StringComparison.Ordinal);
        Assert.Contains("Quality gate: FAILED - 2 new critical or high issue(s).", second.Output, StringComparison.Ordinal);

        // 3. A pull request removes the .NET project: compared with main, two issues are fixed, none new.
        Directory.Delete(Path.Combine(workspace, "api"), recursive: true);
        var pullRequest = await ScanAsync(token, "fix/remove-api", "3333333");
        Assert.Equal(ExitCodes.Success, pullRequest.ExitCode);
        Assert.Contains("Compared with main @ 2222222: 0 new, 1 existing, 2 fixed.", pullRequest.Output, StringComparison.Ordinal);

        await using var db = server.Database.CreateDbContext();
        var mainIssues = await db.Issues
            .Where(i => i.ProjectId == projectId && db.Branches.Any(b => b.Id == i.BranchId && b.IsMain))
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(3, mainIssues.Count);
        Assert.All(mainIssues, i => Assert.Equal(IssueStatus.Open, i.Status)); // main itself has not changed
        Assert.Equal(3, await db.Analyses.CountAsync(a => a.Branch!.ProjectId == projectId, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_wrong_token_is_an_error_not_a_gate_failure()
    {
        CopyFixture("npm-app", "web");

        var result = await ScanAsync("lyd_wrong", "main", "1111111");

        Assert.Equal(ExitCodes.Error, result.ExitCode);
        Assert.Contains("rejected the project token", result.Error, StringComparison.Ordinal);
    }

    private async Task<(int ExitCode, string Output, string Error)> ScanAsync(string token, string branch, string commit)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var environment = new CliEnvironment(
            _ => null,
            (_, t) => new LydiusApiClient(server.CreateClient(t)));

        var exitCode = await LydiusCommandLine.InvokeAsync(
            ["scan", "--path", workspace, "--server", "http://localhost", "--token", token, "--branch", branch, "--commit", commit],
            new InvocationConfiguration { Output = output, Error = error },
            environment,
            TestContext.Current.CancellationToken);

        return (exitCode, output.ToString(), error.ToString());
    }

    private void CopyFixture(string fixture, string target)
    {
        var source = TestPaths.Fixture("sca", fixture);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(workspace, target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }
    }

    public void Dispose() => Directory.Delete(workspace, recursive: true);
}
