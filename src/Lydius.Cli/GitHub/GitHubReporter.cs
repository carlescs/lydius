using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.GitHub;

/// <summary>
/// Reports an analysis to GitHub: a check run with the gate as its conclusion and the new issues as
/// annotations, and on pull requests the summary comment and review comments on the changed lines
/// (<see cref="MergeRequestReporter"/>). Failures are warnings: the exit code already carries the gate.
/// </summary>
internal static class GitHubReporter
{
    public const string CheckName = "Lydius";

    public const int AnnotationsPerRequest = 50; // GitHub's limit
    public const int MaxAnnotations = 500;
    private const int MaxSummaryLength = 65_000; // check run summaries allow 65,535 characters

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
        var summary = MergeRequestReporter.Truncate(result.Summary, MaxSummaryLength);

        try
        {
            await CreateCheckRunAsync(context, github, scanRoot, commit, findings, result, summary, output, error, ct);
        }
        catch (CodeHostException ex)
        {
            MergeRequestReporter.Warn(github, error, "could not create the check run", ex);
        }

        if (context.PullRequest is { } number)
        {
            await MergeRequestReporter.ReportAsync(
                github,
                number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                RepositoryPaths.Prefix(context.Workspace, scanRoot),
                context.PullRequestHeadSha ?? commit,
                findings,
                result,
                output,
                error,
                ct);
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
        var prefix = RepositoryPaths.Prefix(context.Workspace, scanRoot);
        if (prefix is null)
        {
            await error.WriteLineAsync($"warning: GitHub: {scanRoot} is outside GITHUB_WORKSPACE; the check run has no annotations.".AsMemory(), ct);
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

        var title = StatusText.Of(result);
        var batches = annotations.Chunk(AnnotationsPerRequest).ToList();
        var id = await github.CreateCheckRunAsync(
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
            await github.UpdateCheckRunAsync(id, new CheckRunOutput(title, summary, batch), ct);
        }

        await output.WriteLineAsync(
            ($"GitHub: check run \"{CheckName}\" ({(result.Gate == GateStatus.Passed ? "success" : "failure")}) on {Short(headSha)}"
            + (annotations.Count > 0 ? $" with {annotations.Count} annotation(s)." : ".")).AsMemory(),
            ct);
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

    private static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;
}
