using System.CommandLine;
using Lydius.Cli.AzureDevOps;
using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> in Azure Pipelines on Azure Repos: the status and the pull request's comments.</summary>
public sealed class AzureDevOpsReportingTests
{
    private const string HeadSha = FakeMergeRequestHost.HeadSha;
    private static readonly string NuGetApp = TestPaths.Fixture("sca", "nuget-app");

    private readonly FakeLydiusServer server = new();

    [Fact]
    public async Task Pull_request_builds_send_the_request_set_a_status_and_comment()
    {
        server.BaselineFingerprints = [];

        var (exitCode, output, _) = await RunAsync(PullRequestVariables());

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        var upload = Assert.Single(server.Uploads);
        Assert.Equal(
            ("feature/x", HeadSha, new MergeRequestRef("31", "main", null, "https://dev.azure.com/acme/Shop/_git/repo-guid/pullrequest/31")),
            (upload.Branch, upload.CommitSha, upload.MergeRequest));
        Assert.Equal(
            new AzureDevOpsContext(new Uri("https://dev.azure.com/acme/"), "Shop", "repo-guid", "ado-test-token", "31", TestPaths.Fixture()),
            Assert.Single(server.AzureDevOps.Connections));

        var (commit, pullRequest, status) = Assert.Single(server.AzureDevOps.Statuses);
        Assert.Equal((HeadSha, "31", "failed", "lydius", "code-analysis"), (commit, pullRequest, status.State, status.Name, status.Genre));
        Assert.Equal(("Quality gate failed: 2 new, 0 fixed", new Uri("https://lydius.test/analyses/1")), (status.Description, status.TargetUrl));

        Assert.StartsWith(MergeRequestReporter.SummaryMarker + "\n### Lydius summary", Assert.Single(server.AzureDevOps.Comments).Body, StringComparison.Ordinal);
        Assert.Contains("Azure DevOps: status \"lydius\" (failed) on pull request 31.", output, StringComparison.Ordinal);
        Assert.Contains("Azure DevOps: commented on pull request 31.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Branch_builds_get_a_commit_status_only()
    {
        var variables = PullRequestVariables();
        foreach (var name in variables.Keys.Where(k => k.StartsWith("SYSTEM_PULLREQUEST_", StringComparison.Ordinal)).ToList())
        {
            variables.Remove(name);
        }

        await RunAsync(variables);

        var (commit, pullRequest, status) = Assert.Single(server.AzureDevOps.Statuses);
        Assert.Equal(("0123456789abcdef0123456789abcdef01234567", null, "succeeded"), (commit, pullRequest, status.State));
        Assert.Equal(["POST status 0123456789abcdef0123456789abcdef01234567"], server.AzureDevOps.Calls);
    }

    [Fact]
    public async Task Without_the_build_token_it_explains_how_to_map_it()
    {
        var variables = PullRequestVariables();
        variables.Remove("SYSTEM_ACCESSTOKEN");

        var (_, output, _) = await RunAsync(variables);

        Assert.Empty(server.AzureDevOps.Connections);
        Assert.Contains("SYSTEM_ACCESSTOKEN: $(System.AccessToken)", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_azure_devops_turns_reporting_off()
    {
        await RunAsync(PullRequestVariables(), "--no-azure-devops");

        Assert.Empty(server.AzureDevOps.Connections);
    }

    [Fact]
    public async Task Errors_are_warnings_and_the_exit_code_is_the_gate()
    {
        server.BaselineFingerprints = [];
        server.AzureDevOps.FailWith = 401;

        var (exitCode, _, error) = await RunAsync(PullRequestVariables());

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        Assert.Contains("warning: Azure DevOps: could not set the status. Azure DevOps answered 401.", error, StringComparison.Ordinal);
        Assert.Contains("warning: Azure DevOps: could not comment on pull request 31.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Github_repositories_built_in_azure_pipelines_are_not_azure_repos()
    {
        var variables = PullRequestVariables();
        variables["BUILD_REPOSITORY_PROVIDER"] = "GitHub";

        Assert.Null(AzureDevOpsContext.Detect(server.Environment(variables)));
    }

    private static Dictionary<string, string> PullRequestVariables() => new()
    {
        ["TF_BUILD"] = "True",
        ["BUILD_REPOSITORY_PROVIDER"] = "TfsGit",
        ["SYSTEM_COLLECTIONURI"] = "https://dev.azure.com/acme/",
        ["SYSTEM_TEAMPROJECT"] = "Shop",
        ["BUILD_REPOSITORY_ID"] = "repo-guid",
        ["BUILD_SOURCESDIRECTORY"] = TestPaths.Fixture(),
        ["BUILD_SOURCEBRANCHNAME"] = "main",
        ["BUILD_SOURCEVERSION"] = "0123456789abcdef0123456789abcdef01234567",
        ["SYSTEM_ACCESSTOKEN"] = "ado-test-token",
        ["SYSTEM_PULLREQUEST_PULLREQUESTID"] = "31",
        ["SYSTEM_PULLREQUEST_SOURCEBRANCH"] = "refs/heads/feature/x",
        ["SYSTEM_PULLREQUEST_TARGETBRANCH"] = "refs/heads/main",
        ["SYSTEM_PULLREQUEST_SOURCECOMMITID"] = HeadSha,
    };

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(Dictionary<string, string> variables, params string[] extra)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = await LydiusCommandLine.InvokeAsync(
            ["scan", "--path", NuGetApp, "--server", "https://lydius.test", "--token", "lyd_test", .. extra],
            new InvocationConfiguration { Output = output, Error = error },
            server.Environment(variables),
            TestContext.Current.CancellationToken);
        return (exitCode, output.ToString(), error.ToString());
    }
}
