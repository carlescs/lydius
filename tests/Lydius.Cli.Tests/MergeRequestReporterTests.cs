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
            + "SQL built from \\`input\\` @\u200bhere\n\n"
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
    public async Task Later_scans_keep_their_threads_reopen_returning_issues_and_resolve_gone_ones_with_a_reply()
    {
        host.AddFile("a.cs", 1, 2, 3, 4);
        var kept = Sast("r/kept", Severity.High, "a.cs", 1);
        var returning = Sast("r/returning", Severity.High, "a.cs", 2);
        var gone = Sast("r/gone", Severity.High, "a.cs", 3);
        var dismissed = Sast("r/dismissed", Severity.High, "a.cs", 4);
        host.Threads.Add(Ours("t-kept", kept, resolved: false));
        host.Threads.Add(Ours("t-returning", returning, resolved: true));
        host.Threads.Add(Ours("t-gone", gone, resolved: false));
        host.Threads.Add(Ours("t-dismissed", dismissed, resolved: false));
        host.Threads.Add(new HostThread("t-person", Mine: false, MergeRequestReporter.ThreadBody(gone, null), Resolved: false));

        // The dismissed issue is still found, but no longer new.
        var output = await ReportAsync([kept, returning, dismissed], Response(kept, returning));

        Assert.Empty(host.CreatedThreads);
        Assert.Equal(
            [
                "PUT 12 thread t-returning resolved=False", "POST 12 thread t-returning reply",
                "POST 12 thread t-gone reply", "PUT 12 thread t-gone resolved=True",
                "POST 12 thread t-dismissed reply", "PUT 12 thread t-dismissed resolved=True",
            ],
            host.Calls.Where(c => c.Contains("thread t-", StringComparison.Ordinal)));
        Assert.Equal(
            [
                ("t-returning", MergeRequestReporter.ReopenedReply(HeadSha, AnalysisUrl)),
                ("t-gone", MergeRequestReporter.ResolvedReply(isFixed: true, HeadSha, AnalysisUrl)),
                ("t-dismissed", MergeRequestReporter.ResolvedReply(isFixed: false, HeadSha, AnalysisUrl)),
            ],
            host.Replies);
        Assert.StartsWith("✅ **Fixed** in `feedfac`: Lydius no longer finds this issue.", host.Replies[1].Body, StringComparison.Ordinal);
        Assert.StartsWith("✅ **Resolved** in `feedfac`: Lydius still finds this issue", host.Replies[2].Body, StringComparison.Ordinal);
        Assert.Contains(
            "0 new comment(s) on the changed lines of merge request !12, 1 reopened, 2 resolved (1 fixed, 1 no longer new).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Threads_that_are_already_resolved_get_no_reply()
    {
        host.AddFile("a.cs", 1);
        var gone = Sast("r/gone", Severity.High, "a.cs", 1);
        var kept = Sast("r/kept", Severity.High, "a.cs", 1);
        host.Threads.Add(Ours("t-gone", gone, resolved: true));

        await ReportAsync([kept], Response(kept));

        Assert.Empty(host.Replies);
        Assert.DoesNotContain(host.Calls, c => c.Contains("t-gone", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Threads_the_host_could_not_resolve_before_are_resolved_without_a_second_reply()
    {
        host.AddFile("a.cs", 1);
        var gone = Sast("r/gone", Severity.High, "a.cs", 1);
        var kept = Sast("r/kept", Severity.High, "a.cs", 1);
        host.Threads.Add(Ours("t-gone", gone, resolved: false) with { Answered = true });

        var output = await ReportAsync([kept], Response(kept));

        Assert.Empty(host.Replies);
        Assert.Contains("PUT 12 thread t-gone resolved=True", host.Calls);
        Assert.Contains("1 resolved (1 fixed, 0 no longer new)", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Threads_the_host_could_not_resolve_before_are_reopened_when_their_issue_is_new_again()
    {
        host.AddFile("a.cs", 1);
        var returning = Sast("r/returning", Severity.High, "a.cs", 1);
        host.Threads.Add(Ours("t-returning", returning, resolved: false) with { Answered = true });

        await ReportAsync([returning], Response(returning));

        Assert.Contains("PUT 12 thread t-returning resolved=False", host.Calls);
        Assert.Equal([("t-returning", MergeRequestReporter.ReopenedReply(HeadSha, AnalysisUrl))], host.Replies);
    }

    [Fact]
    public async Task A_host_that_would_not_resolve_threads_is_reported_as_a_warning()
    {
        host.AddFile("a.cs", 1);
        var gone = Sast("r/gone", Severity.High, "a.cs", 1);
        var kept = Sast("r/kept", Severity.High, "a.cs", 1);
        host.Threads.Add(Ours("t-gone", gone, resolved: false));
        host.ThreadStateFailure = "GraphQL said no.";
        using var error = new StringWriter();

        await MergeRequestReporter.ReportAsync(
            host, "12", string.Empty, Report([kept], Response(kept), TextWriter.Null, error), TestContext.Current.CancellationToken);

        Assert.Equal(
            "warning: GitLab: could not resolve or reopen the threads on merge request !12; they only carry Lydius's reply. GraphQL said no."
                + Environment.NewLine,
            error.ToString());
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
            host, "12", "services/api/", Report([finding], Response(finding), TextWriter.Null, TextWriter.Null), TestContext.Current.CancellationToken);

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
        await MergeRequestReporter.ReportAsync(
            host, "12", string.Empty, Report(findings, result, output, TextWriter.Null), TestContext.Current.CancellationToken);
        return output.ToString();
    }

    private static CiReport Report(IReadOnlyList<Finding> findings, AnalysisUploadResponse result, TextWriter output, TextWriter error) =>
        new("/src", HeadSha, findings, result, output, error);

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
