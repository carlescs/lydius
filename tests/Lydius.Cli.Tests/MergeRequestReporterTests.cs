using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.Tests;

/// <summary>The comments every host gets: the summary, threads on added lines, reopening and resolving.</summary>
public sealed class MergeRequestReporterTests
{
    private const string HeadSha = FakeMergeRequestHost.HeadSha;
    private static readonly Uri AnalysisUrl = new("https://lydius.test/analyses/1");

    private readonly FakeGitLab host = new();

    [Fact]
    public async Task Later_scans_update_the_ci_tokens_summary_and_leave_others_alone()
    {
        host.Comments.Add(new HostComment("1", Mine: false, MergeRequestReporter.SummaryMarker + "\nquoted by a person"));
        host.Comments.Add(new HostComment("2", Mine: true, MergeRequestReporter.SummaryMarker + "\nold summary"));

        var output = await ReportAsync([], Response());

        Assert.EndsWith("quoted by a person", host.Comments[0].Body, StringComparison.Ordinal);
        Assert.Equal(MergeRequestReporter.SummaryMarker + "\nsummary", host.Comments[1].Body);
        Assert.Contains("GitLab: updated the summary comment on merge request !12.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Clean_requests_get_a_summary_too()
    {
        var output = await ReportAsync([], Response() with { Gate = GateStatus.Passed });

        Assert.Equal(MergeRequestReporter.SummaryMarker + "\nsummary", Assert.Single(host.Comments).Body);
        Assert.Contains("GitLab: commented on merge request !12.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task New_issues_on_added_lines_get_a_thread_each()
    {
        host.AddFile("src/Db.cs", 2, 3);
        var onAdded = Sast("csharp/sql-injection", Severity.High, "src/Db.cs", 2, "SQL built from `input` @here");
        var onContext = Sast("csharp/weak-hash", Severity.Medium, "src/Db.cs", 1);
        var notNew = Sast("csharp/weak-hash", Severity.Medium, "src/Db.cs", 3);

        var output = await ReportAsync([onAdded, onContext, notNew], Response(onAdded, onContext));

        var (path, line, body) = Assert.Single(host.CreatedThreads);
        Assert.Equal(("src/Db.cs", 2), (path, line));
        Assert.Equal(
            MergeRequestReporter.FindingMarker + onAdded.Fingerprint.Value + " -->\n"
            + "🟠 **High** · `csharp/sql-injection`\n\n"
            + "SQL built from \\`input\\` @​here\n\n"
            + "[Rule details](https://lydius.test/rules/csharp/sql-injection) · [Open the analysis in Lydius](https://lydius.test/analyses/1)\n",
            body);
        Assert.Contains("GitLab: 1 new comment(s) on the changed lines of merge request !12.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_finding_spanning_lines_is_commented_on_its_first_added_line()
    {
        host.AddFile("a.cs", 5);
        var finding = Sast("r/x", Severity.High, "a.cs", 3) with { Location = new SourceLocation("a.cs", 3, 6) };

        await ReportAsync([finding], Response(finding));

        Assert.Equal(5, host.CreatedThreads.Single().Line);
    }

    [Fact]
    public async Task Later_scans_keep_their_threads_reopen_returning_issues_and_resolve_gone_ones()
    {
        host.AddFile("a.cs", 1, 2, 3);
        var kept = Sast("r/kept", Severity.High, "a.cs", 1);
        var returning = Sast("r/returning", Severity.High, "a.cs", 2);
        var gone = Sast("r/gone", Severity.High, "a.cs", 3);
        host.Threads.Add(Ours("t-kept", kept, resolved: false));
        host.Threads.Add(Ours("t-returning", returning, resolved: true));
        host.Threads.Add(Ours("t-gone", gone, resolved: false));
        host.Threads.Add(new HostThread("t-person", Mine: false, MergeRequestReporter.ThreadBody(gone, null), Resolved: false));

        var output = await ReportAsync([kept, returning], Response(kept, returning));

        Assert.Empty(host.CreatedThreads);
        Assert.Equal(
            ["PUT 12 thread t-returning resolved=False", "PUT 12 thread t-gone resolved=True"],
            host.Calls.Where(c => c.Contains("resolved", StringComparison.Ordinal)));
        Assert.Contains("0 new comment(s) on the changed lines of merge request !12, 1 reopened, 1 resolved (no longer new).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task At_most_fifty_threads_per_scan_most_severe_first()
    {
        host.AddFile("a.cs", [.. Enumerable.Range(1, 60)]);
        var findings = Enumerable.Range(1, 60).Select(i => Sast($"r/{i}", i == 60 ? Severity.Critical : Severity.Low, "a.cs", i)).ToArray();

        var output = await ReportAsync(findings, Response(findings));

        Assert.Equal(MergeRequestReporter.MaxNewThreads, host.CreatedThreads.Count);
        Assert.Equal(60, host.CreatedThreads[0].Line);
        Assert.Contains("; 10 more only in the summary.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_threads_when_the_request_moved_on()
    {
        host.Head = "0000000000000000000000000000000000000001";
        host.AddFile("a.cs", 1);
        var finding = Sast("r/x", Severity.High, "a.cs", 1);

        var output = await ReportAsync([finding], Response(finding));

        Assert.Empty(host.CreatedThreads);
        Assert.Contains("GitLab: merge request !12 has moved on from feedfac; no comments on the changed lines.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Paths_get_the_scanned_directorys_prefix()
    {
        host.AddFile("services/api/a.cs", 1);
        var finding = Sast("r/x", Severity.High, "a.cs", 1);

        await MergeRequestReporter.ReportAsync(
            host, "12", "services/api/", HeadSha, [finding], Response(finding), TextWriter.Null, TextWriter.Null, TestContext.Current.CancellationToken);

        Assert.Equal("services/api/a.cs", host.CreatedThreads.Single().Path);
    }

    [Fact]
    public async Task First_analyses_get_no_threads()
    {
        host.AddFile("a.cs", 1);
        var finding = Sast("r/x", Severity.High, "a.cs", 1);

        await ReportAsync([finding], Response(finding) with { BaselineAnalysisId = null });

        Assert.DoesNotContain(host.Calls, c => c.Contains("thread", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(MergeRequestReporter.FindingMarker + "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef -->\nbody", true)]
    [InlineData(MergeRequestReporter.FindingMarker + "nothex -->", false)]
    [InlineData(MergeRequestReporter.SummaryMarker, false)]
    [InlineData(null, false)]
    public void Only_the_clis_own_markers_carry_a_fingerprint(string? body, bool expected) =>
        Assert.Equal(expected, MergeRequestReporter.FingerprintOf(body) is not null);

    private async Task<string> ReportAsync(IReadOnlyList<Finding> findings, AnalysisUploadResponse result)
    {
        using var output = new StringWriter();
        await MergeRequestReporter.ReportAsync(host, "12", string.Empty, HeadSha, findings, result, output, TextWriter.Null, TestContext.Current.CancellationToken);
        return output.ToString();
    }

    private static Finding Sast(string ruleId, Severity severity, string path, int line, string message = "m") => new()
    {
        RuleId = ruleId,
        Kind = FindingKind.Sast,
        Severity = severity,
        Message = message,
        Location = new SourceLocation(path, line),
        Fingerprint = Fingerprint.Compute(ruleId, path, null, $"{line}"),
        HelpUri = new Uri($"https://lydius.test/rules/{ruleId}"),
    };

    private static HostThread Ours(string id, Finding finding, bool resolved) =>
        new(id, Mine: true, MergeRequestReporter.ThreadBody(finding, null), resolved);

    private static AnalysisUploadResponse Response(params Finding[] newFindings) => new(
        Guid.NewGuid(), "p", "feature/x", Guid.NewGuid(), "develop", "abc", GateStatus.Failed, "r", newFindings.Length, 0, 0,
        [.. newFindings.Select(f => f.Fingerprint.Value)], AnalysisUrl, "summary");
}
