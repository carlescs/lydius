using System.Text.Json;

namespace Lydius.Cli.GitHub;

/// <summary>A GitHub Actions run, from its environment variables and event payload.</summary>
/// <param name="Repository"><c>owner/name</c>.</param>
/// <param name="Token"><c>GITHUB_TOKEN</c>, which workflows must pass to the step explicitly; null when they don't.</param>
/// <param name="PullRequest">Pull request number on pull request events.</param>
/// <param name="PullRequestHeadSha">The pull request's head commit. <c>GITHUB_SHA</c> is a merge commit GitHub creates, which no check run on the pull request is attached to.</param>
/// <param name="Workspace"><c>GITHUB_WORKSPACE</c>: the repository root, which annotation paths are relative to.</param>
internal sealed record GitHubContext(
    string Repository, Uri ApiUrl, string? Token, int? PullRequest, string? PullRequestHeadSha, string? Workspace)
{
    public static readonly Uri DefaultApiUrl = new("https://api.github.com/");

    /// <returns>Null outside GitHub Actions.</returns>
    public static GitHubContext? Detect(CliEnvironment environment)
    {
        if (!string.Equals(environment.Get("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)
            || environment.Get("GITHUB_REPOSITORY") is not { } repository)
        {
            return null;
        }

        var apiUrl = Uri.TryCreate(environment.Get("GITHUB_API_URL"), UriKind.Absolute, out var configured) ? configured : DefaultApiUrl;
        var (number, headSha) = ReadPullRequest(environment.Get("GITHUB_EVENT_PATH"));
        return new GitHubContext(repository, apiUrl, environment.Get("GITHUB_TOKEN"), number, headSha, environment.Get("GITHUB_WORKSPACE"));
    }

    /// <summary>The head commit of the pull request that triggered this run, if any.</summary>
    public static string? PullRequestHeadShaOf(CliEnvironment environment) => Detect(environment)?.PullRequestHeadSha;

    /// <summary>Reads <c>pull_request.number</c> and <c>pull_request.head.sha</c> from the event payload.</summary>
    private static (int? Number, string? HeadSha) ReadPullRequest(string? eventPath)
    {
        if (eventPath is null || !File.Exists(eventPath))
        {
            return (null, null);
        }

        try
        {
            using var stream = File.OpenRead(eventPath);
            using var payload = JsonDocument.Parse(stream);
            if (!payload.RootElement.TryGetProperty("pull_request", out var pullRequest) || pullRequest.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            int? number = pullRequest.TryGetProperty("number", out var n) && n.TryGetInt32(out var value) ? value : null;
            var sha = pullRequest.TryGetProperty("head", out var head) && head.TryGetProperty("sha", out var s) ? s.GetString() : null;
            return (number, sha);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return (null, null);
        }
    }
}
