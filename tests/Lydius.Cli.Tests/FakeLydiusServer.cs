using Lydius.Cli.Server;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

/// <summary>
/// Stands in for the API: advisories come from the OSV fixtures, and uploads are compared with
/// <see cref="BaselineFingerprints"/> (null means "no baseline yet") using the real gate rule.
/// </summary>
internal sealed class FakeLydiusServer : ILydiusServer
{
    private readonly InMemoryAdvisorySource advisories = InMemoryAdvisorySource.FromFixtures();

    public HashSet<string>? BaselineFingerprints { get; set; }

    public List<AnalysisUploadRequest> Uploads { get; } = [];

    public List<(Uri Server, string Token)> Connections { get; } = [];

    public FakeGitHub GitHub { get; } = new();

    public FakeGitLab GitLab { get; } = new();

    public FakeAzureDevOps AzureDevOps { get; } = new();

    public CliEnvironment Environment(Dictionary<string, string>? variables = null) => new(
        name => variables is not null && variables.TryGetValue(name, out var value) ? value : null,
        (server, token) =>
        {
            Connections.Add((server, token));
            return this;
        },
        github =>
        {
            GitHub.Connections.Add(github);
            return GitHub;
        },
        gitlab =>
        {
            GitLab.Connections.Add(gitlab);
            return GitLab;
        },
        azure =>
        {
            AzureDevOps.Connections.Add(azure);
            return AzureDevOps;
        });

    /// <summary>The rules off by default in the CLI's own plugins, which a real server also reports as off.</summary>
    private static readonly string[] OffByDefault =
        [.. PluginCatalog.Read(PluginCatalog.DefaultPath).Plugins.SelectMany(p => p.Rules).Where(r => !r.EnabledByDefault).Select(r => r.Id)];

    /// <summary>The rules the project turned off, besides those that are off by default.</summary>
    public List<string> DisabledRules { get; } = [];

    /// <summary>The project's paths left out of the analysis and of coverage (ADR 0060).</summary>
    public List<string> AnalysisExclusions { get; } = [];

    public List<string> CoverageExclusions { get; } = [];

    /// <summary>The severities the server gives rules (ADR 0048); empty sends none.</summary>
    public Lydius.Core.Rules.SeverityOverrides SeverityOverrides { get; } = [];

    /// <summary>The project's <c>csharp/cyclomatic-complexity</c> maximum, sent as a rule setting; null sends none (the default).</summary>
    public int? MaxCyclomaticComplexity { get; set; }

    /// <summary>The project's <c>csharp/cognitive-complexity</c> maximum, sent as a rule setting; null sends none (the default).</summary>
    public int? MaxCognitiveComplexity { get; set; }

    public Task<ProjectRulesResponse> GetProjectRulesAsync(CancellationToken ct)
    {
        Lydius.Core.Rules.RuleSettings? settings = null;
        foreach (var (ruleId, max) in new[] { ("csharp/cyclomatic-complexity", MaxCyclomaticComplexity), ("csharp/cognitive-complexity", MaxCognitiveComplexity) })
        {
            if (max is not null)
            {
                settings ??= [];
                settings[ruleId] = new Dictionary<string, System.Text.Json.JsonElement> { ["max"] = System.Text.Json.JsonSerializer.SerializeToElement(max) };
            }
        }

        return Task.FromResult(new ProjectRulesResponse(
            [.. OffByDefault, .. DisabledRules], settings, SeverityOverrides.Count > 0 ? SeverityOverrides : null, [.. AnalysisExclusions], [.. CoverageExclusions]));
    }

    public Task<IReadOnlyList<AdvisoryMatch>> QueryAsync(IReadOnlyList<PackageVersion> packages, CancellationToken ct) =>
        advisories.QueryAsync(packages, ct);

    /// <summary>What <see cref="GetBaselineAsync"/> answers; null for none (the first analysis).</summary>
    public ProjectBaselineResponse? Baseline { get; set; }

    public List<(string Branch, string? TargetBranch)> BaselineRequests { get; } = [];

    public Task<ProjectBaselineResponse?> GetBaselineAsync(string branch, string? targetBranch, CancellationToken ct)
    {
        BaselineRequests.Add((branch, targetBranch));
        return Task.FromResult(Baseline);
    }

    public Task<AnalysisUploadResponse> UploadAnalysisAsync(AnalysisUploadRequest analysis, CancellationToken ct)
    {
        Uploads.Add(analysis);
        var current = analysis.Findings.Select(f => f.Fingerprint).ToHashSet();
        var baseline = BaselineFingerprints;
        var newOnes = baseline is null ? [] : current.Where(fp => !baseline.Contains(fp)).ToList();
        var failing = analysis.Findings.Count(f => newOnes.Contains(f.Fingerprint) && f.Severity >= Severity.High);
        return Task.FromResult(new AnalysisUploadResponse(
            Guid.NewGuid(),
            "fake-project",
            analysis.Branch,
            baseline is null ? null : Guid.NewGuid(),
            baseline is null ? null : analysis.MergeRequest?.TargetBranch ?? "main",
            baseline is null ? null : "0123456789abcdef",
            failing > 0 ? GateStatus.Failed : GateStatus.Passed,
            failing > 0 ? $"{failing} new critical or high issue(s)." : "No new critical or high issues.",
            newOnes.Count,
            current.Count - newOnes.Count,
            baseline is null ? 0 : baseline.Count(fp => !current.Contains(fp)),
            newOnes,
            new Uri("https://lydius.test/analyses/1"),
            $"### Lydius summary\n\n{newOnes.Count} new issue(s).",
            0,
            FixedCode.Count > 0 ? [.. FixedCode] : null,
            analysis.Coverage is null ? null : CoverageTotals.Of(analysis.Coverage)));
    }

    /// <summary>What the upload answers in <see cref="AnalysisUploadResponse.FixedCode"/>.</summary>
    public List<FixedFindingCode> FixedCode { get; } = [];

    public List<(Guid AnalysisId, FixesUploadRequest Request)> FixUploads { get; } = [];

    /// <summary>Thrown by <see cref="UploadFixesAsync"/> when set.</summary>
    public LydiusServerException? FixUploadError { get; set; }

    public Task UploadFixesAsync(Guid analysisId, FixesUploadRequest fixes, CancellationToken ct)
    {
        if (FixUploadError is not null)
        {
            throw FixUploadError;
        }

        FixUploads.Add((analysisId, fixes));
        return Task.CompletedTask;
    }

    /// <summary>The analysis <see cref="GetIssuesAsync"/> reports.</summary>
    public ProjectIssueAnalysis IssueAnalysis { get; set; } = new(
        Guid.Parse("01938000-0000-7000-8000-000000000001"),
        "main",
        "0123456789abcdef",
        new DateTimeOffset(2026, 12, 4, 16, 0, 0, TimeSpan.Zero),
        GateStatus.Passed,
        "No new critical or high issues.",
        null,
        new Uri("https://lydius.test/analyses/01938000-0000-7000-8000-000000000001"));

    /// <summary>Every open issue, already filtered: <see cref="GetIssuesAsync"/> pages through them.</summary>
    public List<ProjectIssue> Issues { get; } = [];

    public List<IssueListQuery> IssueQueries { get; } = [];

    public Dictionary<long, ProjectIssueDetail> IssueDetails { get; } = [];

    public Task<ProjectIssuesResponse> GetIssuesAsync(IssueListQuery query, CancellationToken ct)
    {
        IssueQueries.Add(query);
        return Task.FromResult(new ProjectIssuesResponse(
            IssueAnalysis, [.. Issues.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)], Issues.Count, query.Page, query.PageSize));
    }

    public Task<ProjectIssueDetail> GetIssueAsync(long id, CancellationToken ct) =>
        IssueDetails.TryGetValue(id, out var detail)
            ? Task.FromResult(detail)
            : throw new LydiusServerException($"The Lydius server answered 404 Not Found to the request for issue {id}. The project has no issue {id}.");
}
