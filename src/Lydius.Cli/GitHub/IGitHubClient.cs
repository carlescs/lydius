using System.Text.Json.Serialization;

namespace Lydius.Cli.GitHub;

/// <summary>The GitHub REST calls the CLI makes. Failures throw <see cref="GitHubException"/>.</summary>
internal interface IGitHubClient
{
    Task<long> CreateCheckRunAsync(string repository, CheckRun run, CancellationToken ct);

    /// <summary>Adds annotations to a check run (GitHub takes at most 50 per request).</summary>
    Task UpdateCheckRunAsync(string repository, long checkRunId, CheckRunOutput output, CancellationToken ct);

    Task<IReadOnlyList<IssueComment>> ListCommentsAsync(string repository, int issueNumber, CancellationToken ct);

    Task CreateCommentAsync(string repository, int issueNumber, string body, CancellationToken ct);

    Task UpdateCommentAsync(string repository, long commentId, string body, CancellationToken ct);
}

internal sealed class GitHubException(int? statusCode, string message, Exception? inner = null) : Exception(message, inner)
{
    public int? StatusCode { get; } = statusCode;
}

/// <summary>Body of <c>POST /repos/{owner}/{repo}/check-runs</c> (snake_case on the wire).</summary>
internal sealed record CheckRun(
    string Name, string HeadSha, string Status, string Conclusion, Uri? DetailsUrl, string? ExternalId, CheckRunOutput Output);

internal sealed record CheckRunOutput(string Title, string Summary, IReadOnlyList<CheckRunAnnotation> Annotations);

internal sealed record CheckRunAnnotation(string Path, int StartLine, int EndLine, string AnnotationLevel, string Message, string Title);

internal sealed record IssueComment(long Id, string? Body, IssueCommentUser? User);

internal sealed record IssueCommentUser(string? Login, string? Type)
{
    [JsonIgnore]
    public bool IsBot => string.Equals(Type, "Bot", StringComparison.Ordinal);
}
