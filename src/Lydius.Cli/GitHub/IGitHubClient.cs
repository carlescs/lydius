using Lydius.Cli.Reporting;

namespace Lydius.Cli.GitHub;

/// <summary>A GitHub repository over REST: check runs, and pull request comments and review comments.</summary>
internal interface IGitHubClient : IMergeRequestHost
{
    Task<long> CreateCheckRunAsync(CheckRun run, CancellationToken ct);

    /// <summary>Adds annotations to a check run (GitHub takes at most 50 per request).</summary>
    Task UpdateCheckRunAsync(long checkRunId, CheckRunOutput output, CancellationToken ct);
}

/// <summary>Body of <c>POST /repos/{owner}/{repo}/check-runs</c> (snake_case on the wire).</summary>
internal sealed record CheckRun(
    string Name, string HeadSha, string Status, string Conclusion, Uri? DetailsUrl, string? ExternalId, CheckRunOutput Output);

internal sealed record CheckRunOutput(string Title, string Summary, IReadOnlyList<CheckRunAnnotation> Annotations);

internal sealed record CheckRunAnnotation(string Path, int StartLine, int EndLine, string AnnotationLevel, string Message, string Title);
