using System.Diagnostics;
using Lydius.Core.Contracts;

namespace Lydius.Cli.Git;

/// <summary>
/// Works out which branch and commit are being scanned: explicit options first, then CI variables,
/// then the git checkout itself.
/// </summary>
internal static class Revision
{
    public static async Task<(string? Branch, string? Commit)> ResolveAsync(
        string? branchOption, string? commitOption, CliEnvironment environment, string workingDirectory, CancellationToken ct)
    {
        var branch = branchOption
            ?? environment.Get("LYDIUS_BRANCH")
            ?? environment.Get("GITHUB_HEAD_REF") // pull requests: the source branch
            ?? environment.Get("GITHUB_REF_NAME")
            ?? environment.Get("CI_MERGE_REQUEST_SOURCE_BRANCH_NAME") // GitLab merge request pipelines
            ?? environment.Get("CI_COMMIT_REF_NAME") // GitLab
            ?? BranchName(environment.Get("SYSTEM_PULLREQUEST_SOURCEBRANCH")) // Azure Pipelines pull requests: refs/heads/…
            ?? environment.Get("BUILD_SOURCEBRANCHNAME"); // Azure Pipelines

        var commit = commitOption
            ?? environment.Get("LYDIUS_COMMIT")
            ?? GitHub.GitHubContext.PullRequestHeadShaOf(environment) // GITHUB_SHA is a merge commit on pull requests
            ?? environment.Get("GITHUB_SHA")
            ?? environment.Get("CI_MERGE_REQUEST_SOURCE_BRANCH_SHA") // GitLab merged results pipelines: CI_COMMIT_SHA is a merge commit
            ?? environment.Get("CI_COMMIT_SHA")
            ?? environment.Get("SYSTEM_PULLREQUEST_SOURCECOMMITID") // Azure Pipelines pull requests: BUILD_SOURCEVERSION is a merge commit
            ?? environment.Get("BUILD_SOURCEVERSION");

        if (branch is null)
        {
            var head = await RunGitAsync(workingDirectory, ct, "rev-parse", "--abbrev-ref", "HEAD");
            branch = head is "HEAD" ? null : head; // "HEAD" means a detached checkout: no branch name
        }

        commit ??= await RunGitAsync(workingDirectory, ct, "rev-parse", "HEAD");
        return (branch, commit);
    }

    public const string MergeRequestVariable = "LYDIUS_MERGE_REQUEST";
    public const string TargetBranchVariable = "LYDIUS_TARGET_BRANCH";
    public const string MergeRequestTitleVariable = "LYDIUS_MERGE_REQUEST_TITLE";
    public const string MergeRequestUrlVariable = "LYDIUS_MERGE_REQUEST_URL";

    /// <summary>
    /// The merge (pull) request being scanned: explicit options, then <c>LYDIUS_MERGE_REQUEST</c> and
    /// <c>LYDIUS_TARGET_BRANCH</c>, then the CI's own variables (GitHub Actions pull request events, GitLab
    /// merge request pipelines, Azure Pipelines pull request builds).
    /// </summary>
    /// <returns>The request, or null for a branch scan; an error when only half of it was given explicitly.</returns>
    public static (MergeRequestRef? MergeRequest, string? Error) ResolveMergeRequest(
        string? idOption,
        string? targetOption,
        string? titleOption,
        string? urlOption,
        CliEnvironment environment,
        string branch)
    {
        var id = idOption ?? environment.Get(MergeRequestVariable);
        var target = targetOption ?? environment.Get(TargetBranchVariable);
        string? ciTitle = null;
        string? ciUrl = null;

        if (id is not null || target is not null)
        {
            if (id is null || target is null)
            {
                return (null, $"a merge request needs both its number (--merge-request or ${MergeRequestVariable}) "
                    + $"and its target branch (--target-branch or ${TargetBranchVariable}).");
            }

            if (string.Equals(target, branch, StringComparison.Ordinal))
            {
                return (null, $"the merge request's target branch is the scanned branch ({branch}).");
            }
        }
        else if (titleOption is not null || urlOption is not null)
        {
            return (null, $"a merge request title or URL needs --merge-request (or ${MergeRequestVariable}) "
                + $"and --target-branch (or ${TargetBranchVariable}).");
        }
        else if (environment.Get("CI_MERGE_REQUEST_IID") is { } iid) // GitLab
        {
            (id, target) = (iid, environment.Get("CI_MERGE_REQUEST_TARGET_BRANCH_NAME"));
            ciTitle = environment.Get("CI_MERGE_REQUEST_TITLE");
            ciUrl = GitLabMergeRequestUrl(environment, iid);
        }
        else if (GitHub.GitHubContext.Detect(environment) is { PullRequest: { } number } github)
        {
            (id, target) = (number.ToString(System.Globalization.CultureInfo.InvariantCulture), environment.Get("GITHUB_BASE_REF"));
            ciTitle = github.PullRequestTitle;
            ciUrl = github.PullRequestUrl;
        }
        else if ((environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTNUMBER") ?? environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTID")) is { } azure)
        {
            (id, target) = (azure, BranchName(environment.Get("SYSTEM_PULLREQUEST_TARGETBRANCH")));
            ciTitle = environment.Get("SYSTEM_PULLREQUEST_TITLE");
            ciUrl = AzurePullRequestUrl(environment, azure);
        }

        // A request into the scanned branch itself says nothing new: scan it as a branch.
        if (id is null || target is null || string.Equals(target, branch, StringComparison.Ordinal))
        {
            return (null, null);
        }

        if (urlOption is not null && SanitizeUrl(urlOption) is null)
        {
            return (null, "the merge request URL (--merge-request-url) must be an absolute http(s) URL.");
        }

        var rawUrl = urlOption ?? environment.Get(MergeRequestUrlVariable);
        if (rawUrl is not null && SanitizeUrl(rawUrl) is null && urlOption is null)
        {
            // Ignore invalid env var or fall back? Let explicit env var behave consistently with option if invalid.
            return (null, $"the merge request URL (${MergeRequestUrlVariable}) must be an absolute http(s) URL.");
        }

        var title = SanitizeTitle(titleOption ?? environment.Get(MergeRequestTitleVariable) ?? ciTitle);
        var url = SanitizeUrl(rawUrl ?? ciUrl);
        return (new MergeRequestRef(id, target, title, url), null);
    }

    private static string? GitLabMergeRequestUrl(CliEnvironment environment, string iid)
    {
        var projectUrl = environment.Get("CI_MERGE_REQUEST_PROJECT_URL") ?? environment.Get("CI_PROJECT_URL");
        return projectUrl is null ? null : $"{projectUrl.TrimEnd('/')}/-/merge_requests/{Uri.EscapeDataString(iid)}";
    }

    private static string? AzurePullRequestUrl(CliEnvironment environment, string pullRequestId)
    {
        if (!string.Equals(environment.Get("TF_BUILD"), "true", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(environment.Get("BUILD_REPOSITORY_PROVIDER"), "TfsGit", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var collection = environment.Get("SYSTEM_COLLECTIONURI");
        var project = environment.Get("SYSTEM_TEAMPROJECT");
        var repository = environment.Get("BUILD_REPOSITORY_NAME") ?? environment.Get("BUILD_REPOSITORY_ID");
        var id = environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTID") ?? pullRequestId;
        if (collection is null || project is null || repository is null)
        {
            return null;
        }

        return $"{collection.TrimEnd('/')}/{Uri.EscapeDataString(project)}/_git/{Uri.EscapeDataString(repository)}/pullrequest/{Uri.EscapeDataString(id)}";
    }

    private static string? SanitizeTitle(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var cleaned = string.Create(raw.Length, raw, static (span, src) =>
        {
            for (var i = 0; i < src.Length; i++)
            {
                span[i] = char.IsControl(src[i]) ? ' ' : src[i];
            }
        }).Trim();
        if (cleaned.Length == 0)
        {
            return null;
        }

        return cleaned.Length > MergeRequestRef.MaxTitleLength ? cleaned[..MergeRequestRef.MaxTitleLength].TrimEnd() : cleaned;
    }

    private static string? SanitizeUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        return trimmed.Length <= MergeRequestRef.MaxUrlLength
            && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https"
            ? trimmed
            : null;
    }

    /// <summary>A branch name from a full ref (<c>refs/heads/main</c> → <c>main</c>).</summary>
    private static string? BranchName(string? reference) =>
        reference?.StartsWith("refs/heads/", StringComparison.Ordinal) == true ? reference["refs/heads/".Length..] : reference;

    /// <returns>Trimmed standard output, or null when git is missing or the command fails.</returns>
    internal static async Task<string?> RunGitAsync(string workingDirectory, CancellationToken ct, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(start);
            if (process is null)
            {
                return null;
            }

            // Drain both streams; an unread, full stderr pipe would block git.
            var outputTask = process.StandardOutput.ReadToEndAsync(ct);
            var errorTask = process.StandardError.ReadToEndAsync(ct);
            await Task.WhenAll(outputTask, errorTask);
            await process.WaitForExitAsync(ct);
            var output = await outputTask;
            return process.ExitCode == 0 && output.Trim() is { Length: > 0 } value ? value : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null; // git is not installed
        }
    }
}
