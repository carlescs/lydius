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
        var branch = branchOption ?? BranchFromEnvironment(environment);
        var commit = commitOption ?? CommitFromEnvironment(environment);
        if (branch is null)
        {
            var head = await RunGitAsync(workingDirectory, ct, "rev-parse", "--abbrev-ref", "HEAD");
            branch = head is "HEAD" ? null : head; // "HEAD" means a detached checkout: no branch name
        }

        commit ??= await RunGitAsync(workingDirectory, ct, "rev-parse", "HEAD");
        return (branch, commit);
    }

    private static string? BranchFromEnvironment(CliEnvironment environment) =>
        environment.Get("LYDIUS_BRANCH")
        ?? environment.Get("GITHUB_HEAD_REF") // pull requests: the source branch
        ?? environment.Get("GITHUB_REF_NAME")
        ?? environment.Get("CI_MERGE_REQUEST_SOURCE_BRANCH_NAME") // GitLab merge request pipelines
        ?? environment.Get("CI_COMMIT_REF_NAME") // GitLab
        ?? BranchName(environment.Get("SYSTEM_PULLREQUEST_SOURCEBRANCH")) // Azure Pipelines pull requests: refs/heads/…
        ?? environment.Get("BUILD_SOURCEBRANCHNAME"); // Azure Pipelines

    private static string? CommitFromEnvironment(CliEnvironment environment) =>
        environment.Get("LYDIUS_COMMIT")
        ?? GitHub.GitHubContext.PullRequestHeadShaOf(environment) // GITHUB_SHA is a merge commit on pull requests
        ?? environment.Get("GITHUB_SHA")
        ?? environment.Get("CI_MERGE_REQUEST_SOURCE_BRANCH_SHA") // GitLab merged results pipelines: CI_COMMIT_SHA is a merge commit
        ?? environment.Get("CI_COMMIT_SHA")
        ?? environment.Get("SYSTEM_PULLREQUEST_SOURCECOMMITID") // Azure Pipelines pull requests: BUILD_SOURCEVERSION is a merge commit
        ?? environment.Get("BUILD_SOURCEVERSION");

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
        if (OptionError(id, target, titleOption, urlOption, branch) is { } error)
        {
            return (null, error);
        }

        var ci = id is null && target is null ? FromCi(environment) : null;
        if (ci is not null)
        {
            (id, target) = (ci.Id, ci.TargetBranch);
        }

        // A request into the scanned branch itself says nothing new: scan it as a branch.
        if (id is null || target is null || string.Equals(target, branch, StringComparison.Ordinal))
        {
            return (null, null);
        }

        var rawUrl = urlOption ?? environment.Get(MergeRequestUrlVariable);
        if (UrlError(urlOption, rawUrl) is { } urlError)
        {
            return (null, urlError);
        }

        var title = SanitizeTitle(titleOption ?? environment.Get(MergeRequestTitleVariable) ?? ci?.Title);
        var url = SanitizeUrl(rawUrl ?? ci?.Url);
        return (new MergeRequestRef(id, target, title, url), null);
    }

    /// <summary>What is wrong with the merge request given explicitly (options or <c>LYDIUS_*</c> variables), if anything.</summary>
    private static string? OptionError(string? id, string? target, string? titleOption, string? urlOption, string branch)
    {
        if (id is null && target is null)
        {
            return titleOption is not null || urlOption is not null
                ? $"a merge request title or URL needs --merge-request (or ${MergeRequestVariable}) and --target-branch (or ${TargetBranchVariable})."
                : null;
        }

        if (id is null || target is null)
        {
            return $"a merge request needs both its number (--merge-request or ${MergeRequestVariable}) "
                + $"and its target branch (--target-branch or ${TargetBranchVariable}).";
        }

        return string.Equals(target, branch, StringComparison.Ordinal)
            ? $"the merge request's target branch is the scanned branch ({branch})."
            : null;
    }

    /// <summary>An invalid URL given explicitly: in <c>--merge-request-url</c>, or else in <c>LYDIUS_MERGE_REQUEST_URL</c>.</summary>
    private static string? UrlError(string? urlOption, string? rawUrl)
    {
        if (urlOption is not null && SanitizeUrl(urlOption) is null)
        {
            return "the merge request URL (--merge-request-url) must be an absolute http(s) URL.";
        }

        return urlOption is null && rawUrl is not null && SanitizeUrl(rawUrl) is null
            ? $"the merge request URL (${MergeRequestUrlVariable}) must be an absolute http(s) URL."
            : null;
    }

    /// <summary>A merge request the CI says it is building.</summary>
    private sealed record CiMergeRequest(string Id, string? TargetBranch, string? Title, string? Url);

    /// <summary>The CI's own merge request: GitLab merge request pipelines, GitHub Actions pull request events, Azure Pipelines pull request builds.</summary>
    private static CiMergeRequest? FromCi(CliEnvironment environment)
    {
        if (environment.Get("CI_MERGE_REQUEST_IID") is { } iid) // GitLab
        {
            return new CiMergeRequest(
                iid, environment.Get("CI_MERGE_REQUEST_TARGET_BRANCH_NAME"), environment.Get("CI_MERGE_REQUEST_TITLE"), GitLabMergeRequestUrl(environment, iid));
        }

        if (GitHub.GitHubContext.Detect(environment) is { PullRequest: { } number } github)
        {
            return new CiMergeRequest(
                number.ToString(System.Globalization.CultureInfo.InvariantCulture), environment.Get("GITHUB_BASE_REF"), github.PullRequestTitle, github.PullRequestUrl);
        }

        if ((environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTNUMBER") ?? environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTID")) is { } azure)
        {
            return new CiMergeRequest(
                azure, BranchName(environment.Get("SYSTEM_PULLREQUEST_TARGETBRANCH")), environment.Get("SYSTEM_PULLREQUEST_TITLE"), AzurePullRequestUrl(environment, azure));
        }

        return null;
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
    internal static async Task<string?> RunGitAsync(string workingDirectory, CancellationToken ct, params string[] arguments) =>
        await RunGitRawAsync(workingDirectory, ct, arguments) is { } output && output.Trim() is { Length: > 0 } value ? value : null;

    /// <returns>Standard output as it is (possibly empty), or null when git is missing or the command fails.</returns>
    internal static async Task<string?> RunGitRawAsync(string workingDirectory, CancellationToken ct, params string[] arguments)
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
            return process.ExitCode == 0 ? await outputTask : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null; // git is not installed
        }
    }
}
