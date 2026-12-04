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

    /// <summary>
    /// The merge (pull) request being scanned: explicit options, then <c>LYDIUS_MERGE_REQUEST</c> and
    /// <c>LYDIUS_TARGET_BRANCH</c>, then the CI's own variables (GitHub Actions pull request events, GitLab
    /// merge request pipelines, Azure Pipelines pull request builds).
    /// </summary>
    /// <returns>The request, or null for a branch scan; an error when only half of it was given explicitly.</returns>
    public static (MergeRequestRef? MergeRequest, string? Error) ResolveMergeRequest(
        string? idOption, string? targetOption, CliEnvironment environment, string branch)
    {
        var id = idOption ?? environment.Get(MergeRequestVariable);
        var target = targetOption ?? environment.Get(TargetBranchVariable);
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
        else if (environment.Get("CI_MERGE_REQUEST_IID") is { } iid) // GitLab
        {
            (id, target) = (iid, environment.Get("CI_MERGE_REQUEST_TARGET_BRANCH_NAME"));
        }
        else if (GitHub.GitHubContext.Detect(environment) is { PullRequest: { } number })
        {
            (id, target) = (number.ToString(System.Globalization.CultureInfo.InvariantCulture), environment.Get("GITHUB_BASE_REF"));
        }
        else if ((environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTNUMBER") ?? environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTID")) is { } azure)
        {
            (id, target) = (azure, BranchName(environment.Get("SYSTEM_PULLREQUEST_TARGETBRANCH")));
        }

        // A request into the scanned branch itself says nothing new: scan it as a branch.
        return id is null || target is null || string.Equals(target, branch, StringComparison.Ordinal)
            ? (null, null)
            : (new MergeRequestRef(id, target), null);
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
