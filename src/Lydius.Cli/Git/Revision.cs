using System.Diagnostics;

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
            ?? environment.Get("CI_COMMIT_REF_NAME") // GitLab
            ?? environment.Get("BUILD_SOURCEBRANCHNAME"); // Azure Pipelines

        var commit = commitOption
            ?? environment.Get("LYDIUS_COMMIT")
            ?? GitHub.GitHubContext.PullRequestHeadShaOf(environment) // GITHUB_SHA is a merge commit on pull requests
            ?? environment.Get("GITHUB_SHA")
            ?? environment.Get("CI_COMMIT_SHA")
            ?? environment.Get("BUILD_SOURCEVERSION");

        if (branch is null)
        {
            var head = await RunGitAsync(workingDirectory, ct, "rev-parse", "--abbrev-ref", "HEAD");
            branch = head is "HEAD" ? null : head; // "HEAD" means a detached checkout: no branch name
        }

        commit ??= await RunGitAsync(workingDirectory, ct, "rev-parse", "HEAD");
        return (branch, commit);
    }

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
