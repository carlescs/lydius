using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.GitHub;

/// <summary>
/// Reports an analysis to GitHub: a check run with the gate as its conclusion and the new issues as
/// annotations, and, on pull requests, one summary comment that later scans update. Failures are
/// warnings: the exit code already carries the gate.
/// </summary>
internal static class GitHubReporter
{
    public const string CheckName = "Lydius";

    /// <summary>Hidden first line of the summary comment, to find it again.</summary>
    public const string CommentMarker = "<!-- lydius:summary -->";

    public const int AnnotationsPerRequest = 50; // GitHub's limit
    public const int MaxAnnotations = 500;
    private const int MaxSummaryLength = 65_000; // check run summaries and comments allow 65,535 characters

    public static async Task ReportAsync(
        GitHubContext context,
        IGitHubClient github,
        string scanRoot,
        string commit,
        IReadOnlyList<Finding> findings,
        AnalysisUploadResponse result,
        TextWriter output,
        TextWriter error,
        CancellationToken ct)
    {
        var summary = result.Summary.Length <= MaxSummaryLength ? result.Summary : result.Summary[..MaxSummaryLength] + "\n\n…";

        try
        {
            await CreateCheckRunAsync(context, github, scanRoot, commit, findings, result, summary, output, error, ct);
        }
        catch (GitHubException ex)
        {
            Warn(error, "could not create the check run", ex);
        }

        if (context.PullRequest is not { } number)
        {
            return;
        }

        try
        {
            await UpsertCommentAsync(context.Repository, number, github, result, summary, output, ct);
        }
        catch (GitHubException ex)
        {
            Warn(error, $"could not comment on pull request #{number}", ex);
        }
    }

    private static async Task CreateCheckRunAsync(
        GitHubContext context,
        IGitHubClient github,
        string scanRoot,
        string commit,
        IReadOnlyList<Finding> findings,
        AnalysisUploadResponse result,
        string summary,
        TextWriter output,
        TextWriter error,
        CancellationToken ct)
    {
        var headSha = context.PullRequestHeadSha ?? commit;
        var annotations = new List<CheckRunAnnotation>();
        var prefix = PathPrefix(context.Workspace, scanRoot);
        if (prefix is null)
        {
            error.WriteLine($"warning: GitHub: {scanRoot} is outside GITHUB_WORKSPACE; the check run has no annotations.");
        }
        else
        {
            var isNew = result.NewFingerprints.ToHashSet(StringComparer.OrdinalIgnoreCase);
            annotations.AddRange(findings
                .Where(f => isNew.Contains(f.Fingerprint.Value))
                .OrderByDescending(f => f.Severity).ThenBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)
                .Take(MaxAnnotations)
                .Select(f => Annotation(f, prefix)));
        }

        var title = result.BaselineAnalysisId is null
            ? "Baseline established"
            : $"Quality gate {(result.Gate == GateStatus.Passed ? "passed" : "failed")}: {result.NewIssues} new, {result.FixedIssues} fixed";
        var batches = annotations.Chunk(AnnotationsPerRequest).ToList();
        var id = await github.CreateCheckRunAsync(
            context.Repository,
            new CheckRun(
                CheckName,
                headSha,
                "completed",
                result.Gate == GateStatus.Passed ? "success" : "failure",
                result.AnalysisUrl,
                result.AnalysisId.ToString(),
                new CheckRunOutput(title, summary, batches.Count > 0 ? batches[0] : [])),
            ct);
        foreach (var batch in batches.Skip(1))
        {
            await github.UpdateCheckRunAsync(context.Repository, id, new CheckRunOutput(title, summary, batch), ct);
        }

        output.WriteLine(
            $"GitHub: check run \"{CheckName}\" ({(result.Gate == GateStatus.Passed ? "success" : "failure")}) on {Short(headSha)}"
            + (annotations.Count > 0 ? $" with {annotations.Count} annotation(s)." : "."));
    }

    private static async Task UpsertCommentAsync(
        string repository, int number, IGitHubClient github, AnalysisUploadResponse result, string summary, TextWriter output, CancellationToken ct)
    {
        var body = CommentMarker + "\n" + summary;
        var existing = (await github.ListCommentsAsync(repository, number, ct))
            .LastOrDefault(c => c.User?.IsBot == true && c.Body?.StartsWith(CommentMarker, StringComparison.Ordinal) == true);
        if (existing is not null)
        {
            await github.UpdateCommentAsync(repository, existing.Id, body, ct);
            output.WriteLine($"GitHub: updated the summary comment on pull request #{number}.");
        }
        else if (result.NewIssues > 0 || result.Gate == GateStatus.Failed)
        {
            await github.CreateCommentAsync(repository, number, body, ct);
            output.WriteLine($"GitHub: commented on pull request #{number}.");
        }
        else
        {
            output.WriteLine($"GitHub: no new issues, so no comment on pull request #{number}.");
        }
    }

    private static CheckRunAnnotation Annotation(Finding finding, string prefix)
    {
        var line = finding.Location.StartLine ?? 1;
        var message = finding.HelpUri is null ? finding.Message : $"{finding.Message}\n{finding.HelpUri.AbsoluteUri}";
        return new CheckRunAnnotation(
            prefix + finding.Location.FilePath,
            line,
            Math.Max(line, finding.Location.EndLine ?? line),
            finding.Severity switch
            {
                >= Severity.High => "failure",
                Severity.Medium => "warning",
                _ => "notice",
            },
            message,
            $"{finding.RuleId} ({finding.Severity})");
    }

    /// <summary>
    /// What to put before workspace-relative paths so they are relative to the repository root
    /// (<c>GITHUB_WORKSPACE</c>), as annotations need; null when the scanned directory is outside it.
    /// </summary>
    internal static string? PathPrefix(string? repositoryRoot, string scanRoot)
    {
        if (repositoryRoot is null)
        {
            return string.Empty;
        }

        var relative = Path.GetRelativePath(Path.GetFullPath(repositoryRoot), Path.GetFullPath(scanRoot));
        if (relative == ".")
        {
            return string.Empty;
        }

        return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)
            ? null
            : relative.Replace('\\', '/') + "/";
    }

    private static void Warn(TextWriter error, string what, GitHubException ex)
    {
        error.WriteLine($"warning: GitHub: {what}. {ex.Message}");
        if (ex.StatusCode is 403 or 404)
        {
            error.WriteLine(
                "warning: GitHub: the workflow needs `permissions: checks: write, pull-requests: write`. "
                + "Pull requests from forks only get a read-only token; the exit code still reports the gate.");
        }
    }

    private static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;
}
