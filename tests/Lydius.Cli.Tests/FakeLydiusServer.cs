using Lydius.Cli.Server;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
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

    /// <summary>What <see cref="GetDisabledRulesAsync"/> answers.</summary>
    public List<string> DisabledRules { get; } = [];

    public Task<IReadOnlyList<string>> GetDisabledRulesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>(DisabledRules);

    public Task<IReadOnlyList<AdvisoryMatch>> QueryAsync(IReadOnlyList<PackageVersion> packages, CancellationToken ct) =>
        advisories.QueryAsync(packages, ct);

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
            $"### Lydius summary\n\n{newOnes.Count} new issue(s)."));
    }
}
