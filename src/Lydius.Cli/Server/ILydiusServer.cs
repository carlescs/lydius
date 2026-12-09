using Lydius.Analyzers.Sca;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.Server;

/// <summary>What the CLI needs from a Lydius server.</summary>
internal interface ILydiusServer : IAdvisorySource
{
    /// <summary>
    /// The token's project's rule settings: the rules it turned off and its rule parameter values. Nothing is off and
    /// defaults apply when the server predates them.
    /// </summary>
    Task<ProjectRulesResponse> GetProjectRulesAsync(CancellationToken ct);

    /// <summary>
    /// The analysis an upload of <paramref name="branch"/> (into <paramref name="targetBranch"/> for a merge request) would be
    /// compared with; null when there is none, or the server predates the question (ADR 0048).
    /// </summary>
    Task<ProjectBaselineResponse?> GetBaselineAsync(string branch, string? targetBranch, CancellationToken ct);

    Task<AnalysisUploadResponse> UploadAnalysisAsync(AnalysisUploadRequest analysis, CancellationToken ct);

    /// <summary>Uploads the code that fixed the baseline's findings, after the analysis (ADR 0041).</summary>
    Task UploadFixesAsync(Guid analysisId, FixesUploadRequest fixes, CancellationToken ct);

    /// <summary>One page of the open issues of the token's project (ADR 0030).</summary>
    Task<ProjectIssuesResponse> GetIssuesAsync(IssueListQuery query, CancellationToken ct);

    Task<ProjectIssueDetail> GetIssueAsync(long id, CancellationToken ct);
}

/// <summary>Filters of <c>GET /api/project/issues</c>; null and empty ones are left out.</summary>
internal sealed record IssueListQuery(
    string? Branch = null,
    IReadOnlyList<Severity>? Severities = null,
    IReadOnlyList<FindingKind>? Kinds = null,
    string? RuleId = null,
    string? Path = null,
    bool NewOnly = false,
    int Page = 1,
    int PageSize = ProjectIssuesResponse.DefaultPageSize)
{
    public string ToQueryString()
    {
        var parts = new List<string>();
        Add("branch", Branch);
        foreach (var severity in Severities ?? [])
        {
            Add("severity", severity.ToString());
        }

        foreach (var kind in Kinds ?? [])
        {
            Add("kind", kind.ToString());
        }

        Add("ruleId", RuleId);
        Add("path", Path);
        Add("newOnly", NewOnly ? "true" : null);
        Add("page", Page.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add("pageSize", PageSize.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return string.Join('&', parts);

        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parts.Add($"{name}={Uri.EscapeDataString(value)}");
            }
        }
    }
}
