using Lydius.Cli.GitHub;
using Lydius.Cli.GitLab;
using Lydius.Cli.Server;

namespace Lydius.Cli;

/// <summary>Everything the CLI reads from or calls outside its arguments. Tests substitute every part.</summary>
/// <param name="GetVariable">Environment variable lookup.</param>
/// <param name="CreateServer">Server client for a URL and project token.</param>
/// <param name="CreateGitHub">GitHub client for an API URL and token.</param>
/// <param name="CreateGitLab">GitLab client for a v4 API URL and token.</param>
internal sealed record CliEnvironment(
    Func<string, string?> GetVariable,
    Func<Uri, string, ILydiusServer> CreateServer,
    Func<Uri, string, IGitHubClient> CreateGitHub,
    Func<Uri, string, IGitLabClient> CreateGitLab)
{
    public static CliEnvironment Default { get; } = new(
        Environment.GetEnvironmentVariable,
        (server, token) => new LydiusApiClient(LydiusApiClient.CreateHttpClient(server, token)),
        (api, token) => new GitHubApiClient(GitHubApiClient.CreateHttpClient(api, token)),
        (api, token) => new GitLabApiClient(GitLabApiClient.CreateHttpClient(api, token)));

    public string? Get(string name) => GetVariable(name) is { Length: > 0 } value ? value.Trim() : null;
}
