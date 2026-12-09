using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Text;

namespace Lydius.Cli.Reporting;

/// <summary>
/// Comments on a pull or merge request, the same way on every host: one summary comment, posted by the first
/// scan even when nothing is new and updated by later scans, and a thread on each new issue that sits on a line the
/// request adds. Threads of issues that are no longer new are resolved with a reply that says why (fixed, or still
/// found but no longer new), and reopened with a reply if they come back. Failures are warnings: the exit code
/// already carries the gate.
/// </summary>
internal static class MergeRequestReporter
{
    /// <summary>Hidden first line of the summary comment, to find it again.</summary>
    public const string SummaryMarker = "<!-- lydius:summary -->";

    /// <summary>Hidden first line of a finding's thread, followed by its fingerprint and <c> --></c>.</summary>
    public const string FindingMarker = "<!-- lydius:finding:";

    /// <summary>Most threads one scan starts; the summary lists the rest.</summary>
    public const int MaxNewThreads = 50;

    /// <summary>Fits every host's comment limit (GitHub's is 65,536 characters).</summary>
    public const int MaxCommentLength = 65_000;

    /// <param name="pathPrefix">
    /// What makes finding paths (relative to the scanned directory) relative to the repository root; null when
    /// the scanned directory is outside the checkout, which leaves the diff alone.
    /// </param>
    public static async Task ReportAsync(
        IMergeRequestHost host,
        string mergeRequest,
        string? pathPrefix,
        string commit,
        IReadOnlyList<Finding> findings,
        AnalysisUploadResponse result,
        TextWriter output,
        TextWriter error,
        CancellationToken ct)
    {
        try
        {
            await UpsertSummaryAsync(host, mergeRequest, result, output, ct);
        }
        catch (CodeHostException ex)
        {
            Warn(host, error, $"could not comment on {host.Describe(mergeRequest)}", ex);
        }

        try
        {
            await CommentOnChangesAsync(host, mergeRequest, pathPrefix, commit, findings, result, output, error, ct);
        }
        catch (CodeHostException ex)
        {
            Warn(host, error, $"could not comment on the changes of {host.Describe(mergeRequest)}", ex);
        }
    }

    private static async Task UpsertSummaryAsync(
        IMergeRequestHost host, string mergeRequest, AnalysisUploadResponse result, TextWriter output, CancellationToken ct)
    {
        var body = SummaryMarker + "\n" + Truncate(result.Summary, MaxCommentLength);
        var existing = (await host.ListCommentsAsync(mergeRequest, ct))
            .LastOrDefault(c => c.Mine && c.Body.StartsWith(SummaryMarker, StringComparison.Ordinal));
        if (existing is not null)
        {
            await host.UpdateCommentAsync(mergeRequest, existing, body, ct);
            await output.WriteLineAsync($"{host.Name}: updated the summary comment on {host.Describe(mergeRequest)}.".AsMemory(), ct);
        }
        else
        {
            await host.CreateCommentAsync(mergeRequest, body, ct);
            await output.WriteLineAsync($"{host.Name}: commented on {host.Describe(mergeRequest)}.".AsMemory(), ct);
        }
    }

    private static async Task CommentOnChangesAsync(
        IMergeRequestHost host,
        string mergeRequest,
        string? pathPrefix,
        string commit,
        IReadOnlyList<Finding> findings,
        AnalysisUploadResponse result,
        TextWriter output,
        TextWriter error,
        CancellationToken ct)
    {
        if (result.BaselineAnalysisId is null)
        {
            return; // nothing is new on a first analysis
        }

        if (pathPrefix is null)
        {
            await error.WriteLineAsync($"warning: {host.Name}: the scanned directory is outside the checkout; no comments on the changed lines.".AsMemory(), ct);
            return;
        }

        var isNew = result.NewFingerprints.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ours = (await host.ListLineThreadsAsync(mergeRequest, ct))
            .Where(t => t.Mine)
            .Select(t => (Thread: t, Fingerprint: FingerprintOf(t.Body)))
            .Where(x => x.Fingerprint is not null)
            .GroupBy(x => x.Fingerprint!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Thread, StringComparer.OrdinalIgnoreCase);

        if (isNew.Count == 0 && ours.Count == 0)
        {
            return; // nothing to comment on or resolve
        }

        var changes = await host.GetChangedLinesAsync(mergeRequest, commit, ct);
        if (changes is null)
        {
            // Line numbers of this scan would not match the request's current diff.
            await output.WriteLineAsync($"{host.Name}: {host.Describe(mergeRequest)} has moved on from {Short(commit)}; no comments on the changed lines.".AsMemory(), ct);
            return;
        }

        var onAddedLines = findings
            .Where(f => isNew.Contains(f.Fingerprint.Value))
            .OrderByDescending(f => f.Severity).ThenBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)
            .DistinctBy(f => f.Fingerprint.Value.ToLowerInvariant())
            .Select(f => (Finding: f, Path: pathPrefix + f.Location.FilePath, Line: AddedLine(f, pathPrefix, changes)))
            .Where(x => x.Line is not null)
            .ToList();

        var (created, reopened, skipped) = await CommentOnLinesAsync(host, mergeRequest, changes, onAddedLines, ours, commit, result, ct);
        var (resolved, fixedCount) = await ResolveThreadsAsync(host, mergeRequest, ours, isNew, findings, commit, result, ct);
        var summary =
            $"{host.Name}: {created} new comment(s) on the changed lines of {host.Describe(mergeRequest)}"
            + (reopened > 0 ? $", {reopened} reopened" : string.Empty)
            + (resolved > 0 ? $", {resolved} resolved ({fixedCount} fixed, {resolved - fixedCount} no longer new)" : string.Empty)
            + (skipped > 0 ? $"; {skipped} more only in the summary" : string.Empty)
            + ".";
        await output.WriteLineAsync(summary.AsMemory(), ct);
        if (resolved + reopened > 0 && host.ThreadStateFailure is { } failure)
        {
            await error.WriteLineAsync(
                $"warning: {host.Name}: could not resolve or reopen the threads on {host.Describe(mergeRequest)}; they only carry Lydius's reply. {failure}".AsMemory(), ct);
        }
    }

    /// <summary>
    /// Comments on each new finding on an added line, up to <see cref="MaxNewThreads"/>; a finding that already has a
    /// thread reopens it if it was resolved.
    /// </summary>
    private static async Task<(int Created, int Reopened, int Skipped)> CommentOnLinesAsync(
        IMergeRequestHost host,
        string mergeRequest,
        ChangedLines changes,
        List<(Finding Finding, string Path, int? Line)> onAddedLines,
        Dictionary<string, HostThread> ours,
        string commit,
        AnalysisUploadResponse result,
        CancellationToken ct)
    {
        int created = 0, reopened = 0, skipped = 0;
        foreach (var (finding, path, line) in onAddedLines)
        {
            if (ours.TryGetValue(finding.Fingerprint.Value, out var thread))
            {
                if (thread.Resolved || thread.Answered)
                {
                    await host.SetThreadResolvedAsync(mergeRequest, thread, resolved: false, ct);
                    await host.ReplyToThreadAsync(mergeRequest, thread, ReopenedReply(commit, result.AnalysisUrl), ct);
                    reopened++;
                }

                continue;
            }

            if (created == MaxNewThreads)
            {
                skipped++;
                continue;
            }

            await host.CreateLineThreadAsync(mergeRequest, changes, path, line!.Value, ThreadBody(finding, result.AnalysisUrl), ct);
            created++;
        }

        return (created, reopened, skipped);
    }

    /// <summary>Resolves the open threads of findings that are no longer new, saying whether each was fixed.</summary>
    private static async Task<(int Resolved, int Fixed)> ResolveThreadsAsync(
        IMergeRequestHost host,
        string mergeRequest,
        Dictionary<string, HostThread> ours,
        HashSet<string> isNew,
        IReadOnlyList<Finding> findings,
        string commit,
        AnalysisUploadResponse result,
        CancellationToken ct)
    {
        var found = findings.Select(f => f.Fingerprint.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int resolved = 0, fixedCount = 0;
        foreach (var (fingerprint, thread) in ours.Where(x => !isNew.Contains(x.Key) && !x.Value.Resolved))
        {
            var isFixed = !found.Contains(fingerprint);
            if (!thread.Answered)
            {
                await host.ReplyToThreadAsync(mergeRequest, thread, ResolvedReply(isFixed, commit, result.AnalysisUrl), ct);
            }

            await host.SetThreadResolvedAsync(mergeRequest, thread, resolved: true, ct);
            resolved++;
            fixedCount += isFixed ? 1 : 0;
        }

        return (resolved, fixedCount);
    }

    /// <summary>The first line of the finding that the request adds, if any.</summary>
    private static int? AddedLine(Finding finding, string prefix, ChangedLines changes)
    {
        if (finding.Location.StartLine is not { } start || !changes.Files.TryGetValue(prefix + finding.Location.FilePath, out var file))
        {
            return null;
        }

        var end = Math.Max(start, finding.Location.EndLine ?? start);
        for (var line = start; line <= end; line++)
        {
            if (file.AddedLines.Contains(line))
            {
                return line;
            }
        }

        return null;
    }

    internal static string ThreadBody(Finding finding, Uri? analysisUrl)
    {
        var links = new List<string>();
        if (finding.HelpUri is { } help)
        {
            links.Add(Markdown.Link("Rule details", help));
        }

        if (analysisUrl is not null)
        {
            links.Add(Markdown.Link("Open the analysis in Lydius", analysisUrl));
        }

        return $"{FindingMarker}{finding.Fingerprint.Value.ToLowerInvariant()} -->\n"
            + $"{Markdown.Icon(finding.Severity)} **{finding.Severity}** · {Markdown.Code(finding.RuleId)}\n\n"
            + $"{Markdown.Escape(Truncate(finding.Message, 1000))}\n"
            + (links.Count > 0 ? "\n" + string.Join(" · ", links) + "\n" : string.Empty);
    }

    /// <summary>The reply on a thread the CLI resolves: the issue is gone, or is still found but no longer new (dismissed, or on the target branch too).</summary>
    internal static string ResolvedReply(bool isFixed, string commit, Uri? analysisUrl) =>
        (isFixed
            ? $"✅ **Fixed** in {Markdown.Code(Short(commit))}: Lydius no longer finds this issue."
            : $"✅ **Resolved** in {Markdown.Code(Short(commit))}: Lydius still finds this issue, but no longer counts it as new here "
                + "(it was dismissed, or the target branch has it too).")
        + AnalysisLink(analysisUrl);

    /// <summary>The reply on a resolved thread the CLI reopens because its issue is new again.</summary>
    internal static string ReopenedReply(string commit, Uri? analysisUrl) =>
        $"⚠️ **Reopened** in {Markdown.Code(Short(commit))}: Lydius reports this issue as new again." + AnalysisLink(analysisUrl);

    private static string AnalysisLink(Uri? analysisUrl) =>
        analysisUrl is null ? string.Empty : "\n\n" + Markdown.Link("Open the analysis in Lydius", analysisUrl);

    /// <summary>The fingerprint in a thread the CLI started; null for any other text.</summary>
    internal static string? FingerprintOf(string? body)
    {
        if (body is null || !body.StartsWith(FindingMarker, StringComparison.Ordinal))
        {
            return null;
        }

        var end = body.IndexOf(" -->", FindingMarker.Length, StringComparison.Ordinal);
        var fingerprint = end < 0 ? null : body[FindingMarker.Length..end];
        return fingerprint is { Length: 64 } && fingerprint.All(Uri.IsHexDigit) ? fingerprint : null;
    }

    /// <summary>Whether two SHAs name the same commit (either may be abbreviated, at least 7 characters).</summary>
    internal static bool SameCommit(string a, string b) =>
        a.Length >= 7 && b.Length >= 7
        && (a.StartsWith(b, StringComparison.OrdinalIgnoreCase) || b.StartsWith(a, StringComparison.OrdinalIgnoreCase));

    internal static void Warn(IMergeRequestHost host, TextWriter error, string what, CodeHostException ex)
    {
        error.WriteLine($"warning: {host.Name}: {what}. {ex.Message}");
        if (ex.StatusCode is 401 or 403 or 404 && host.PermissionHint is { } hint)
        {
            error.WriteLine($"warning: {host.Name}: {hint}");
        }
    }

    internal static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";

    internal static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;
}
