using Lydius.Cli.AzureDevOps;
using Lydius.Cli.GitHub;
using Lydius.Cli.GitLab;
using Lydius.Cli.Server;

namespace Lydius.Cli;

/// <summary>Everything the CLI reads from or calls outside its arguments. Tests substitute every part.</summary>
/// <param name="GetVariable">Environment variable lookup.</param>
/// <param name="CreateServer">Server client for a URL and project token.</param>
/// <param name="CreateGitHub">GitHub client for the run's repository (the context has a token).</param>
/// <param name="CreateGitLab">GitLab client for the job's project (the context has a token).</param>
/// <param name="CreateAzureDevOps">Azure DevOps client for the run's repository (the context has a token).</param>
internal sealed record CliEnvironment(
    Func<string, string?> GetVariable,
    Func<Uri, string, ILydiusServer> CreateServer,
    Func<GitHubContext, IGitHubClient> CreateGitHub,
    Func<GitLabContext, IGitLabClient> CreateGitLab,
    Func<AzureDevOpsContext, IAzureDevOpsClient> CreateAzureDevOps)
{
    public static CliEnvironment Default { get; } = new(
        Environment.GetEnvironmentVariable,
        (server, token) => new LydiusApiClient(LydiusApiClient.CreateHttpClient(server, token)),
        github => new GitHubApiClient(GitHubApiClient.CreateHttpClient(github.ApiUrl, github.Token!), github.Repository),
        gitlab => new GitLabApiClient(GitLabApiClient.CreateHttpClient(gitlab.ApiUrl, gitlab.Token!), gitlab.Project),
        azure => new AzureDevOpsClient(AzureDevOpsClient.CreateHttpClient(azure.CollectionUrl, azure.Token!), azure.Project, azure.RepositoryId));

    public string? Get(string name) => GetVariable(name) is { Length: > 0 } value ? value.Trim() : null;
}
