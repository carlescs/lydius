using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Text;

namespace Lydius.Cli.GitLab;

/// <summary>
/// Reports an analysis to GitLab: a commit status with the gate, and, in merge request pipelines, one
/// summary note that later scans update plus a discussion on each new issue on a line the merge request
/// adds. Discussions of issues that are no longer new are resolved. Failures are warnings: the exit code
/// already carries the gate.
/// </summary>
internal static class GitLabReporter
{
    public const string StatusName = "Lydius";

    /// <summary>Hidden first line of the summary note, to find it again.</summary>
    public const string NoteMarker = "<!-- lydius:summary -->";

    /// <summary>Hidden first line of a finding's discussion, followed by its fingerprint and <c> --></c>.</summary>
    public const string FindingMarker = "<!-- lydius:finding:";

    /// <summary>Most discussions one scan starts; the summary note lists the rest.</summary>
    public const int MaxNewDiscussions = 50;

    private const int MaxNoteLength = 100_000;
    private const int MaxDescriptionLength = 255;

    public static async Task ReportAsync(
        GitLabContext context,
        IGitLabClient gitlab,
        string scanRoot,
        string commit,
        IReadOnlyList<Finding> findings,
        AnalysisUploadResponse result,
        TextWriter output,
        TextWriter error,
        CancellationToken ct)
    {
        try
        {
            await SetStatusAsync(context, gitlab, commit, result, output, ct);
        }
        catch (GitLabException ex)
        {
            Warn(error, "could not set the commit status", ex);
        }

        if (context.MergeRequestIid is not { } iid)
        {
            return;
        }

        GitLabUser me;
        try
        {
            me = await gitlab.GetCurrentUserAsync(ct);
        }
        catch (GitLabException ex)
        {
            Warn(error, $"could not read the token's user, so merge request !{iid} gets no comments", ex);
            return;
        }

        try
        {
            await UpsertNoteAsync(context.Project, iid, gitlab, me, result, output, ct);
        }
        catch (GitLabException ex)
        {
            Warn(error, $"could not comment on merge request !{iid}", ex);
        }

        try
        {
            await DecorateDiffAsync(context, iid, gitlab, me, scanRoot, commit, findings, result, output, error, ct);
        }
        catch (GitLabException ex)
        {
            Warn(error, $"could not comment on the changes of merge request !{iid}", ex);
        }
    }

    private static async Task SetStatusAsync(
        GitLabContext context, IGitLabClient gitlab, string commit, AnalysisUploadResponse result, TextWriter output, CancellationToken ct)
    {
        var passed = result.Gate == GateStatus.Passed;
        var description = result.BaselineAnalysisId is null
            ? "Baseline established"
            : $"Quality gate {(passed ? "passed" : "failed")}: {result.NewIssues} new, {result.FixedIssues} fixed";
        await gitlab.SetCommitStatusAsync(
            context.Project,
            commit,
            new CommitStatus(passed ? "success" : "failed", StatusName, result.AnalysisUrl, Truncate(description, MaxDescriptionLength), context.PipelineId),
            ct);
        output.WriteLine($"GitLab: commit status \"{StatusName}\" ({(passed ? "success" : "failed")}) on {Short(commit)}.");
    }

    private static async Task UpsertNoteAsync(
        string project, int iid, IGitLabClient gitlab, GitLabUser me, AnalysisUploadResponse result, TextWriter output, CancellationToken ct)
    {
        var body = NoteMarker + "\n" + Truncate(result.Summary, MaxNoteLength);
        var existing = (await gitlab.ListNotesAsync(project, iid, ct))
            .LastOrDefault(n => !n.System && n.Author?.Id == me.Id && n.Body?.StartsWith(NoteMarker, StringComparison.Ordinal) == true);
        if (existing is not null)
        {
            await gitlab.UpdateNoteAsync(project, iid, existing.Id, body, ct);
            output.WriteLine($"GitLab: updated the summary comment on merge request !{iid}.");
        }
        else if (result.NewIssues > 0 || result.Gate == GateStatus.Failed)
        {
            await gitlab.CreateNoteAsync(project, iid, body, ct);
            output.WriteLine($"GitLab: commented on merge request !{iid}.");
        }
        else
        {
            output.WriteLine($"GitLab: no new issues, so no comment on merge request !{iid}.");
        }
    }

    /// <summary>One discussion per new issue on an added line; resolves the CLI's discussions of issues no longer new.</summary>
    private static async Task DecorateDiffAsync(
        GitLabContext context,
        int iid,
        IGitLabClient gitlab,
        GitLabUser me,
        string scanRoot,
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

        var prefix = RepositoryPaths.Prefix(context.ProjectDir, scanRoot);
        if (prefix is null)
        {
            error.WriteLine($"warning: GitLab: {scanRoot} is outside CI_PROJECT_DIR; no comments on the changed lines.");
            return;
        }

        var mergeRequest = await gitlab.GetMergeRequestAsync(context.Project, iid, ct);
        if (mergeRequest.DiffRefs is not { } refs)
        {
            output.WriteLine($"GitLab: merge request !{iid} has no diff yet; no comments on the changed lines.");
            return;
        }

        if (!SameCommit(refs.HeadSha, commit))
        {
            // Line numbers of this scan would not match the merge request's current diff.
            output.WriteLine($"GitLab: merge request !{iid} is now at {Short(refs.HeadSha)}, not {Short(commit)}; no comments on the changed lines.");
            return;
        }

        var added = (await gitlab.ListDiffsAsync(context.Project, iid, ct))
            .Where(d => !d.DeletedFile)
            .GroupBy(d => d.NewPath, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (g.First().OldPath, Lines: UnifiedDiff.AddedLines(g.First().Diff)), StringComparer.Ordinal);

        var isNew = result.NewFingerprints.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var onChangedLines = findings
            .Where(f => isNew.Contains(f.Fingerprint.Value))
            .OrderByDescending(f => f.Severity).ThenBy(f => f.Location.FilePath, StringComparer.Ordinal).ThenBy(f => f.Location.StartLine)
            .DistinctBy(f => f.Fingerprint.Value.ToLowerInvariant())
            .Select(f => (Finding: f, Path: prefix + f.Location.FilePath, Line: AddedLine(f, prefix, added)))
            .Where(x => x.Line is not null)
            .ToList();

        var ours = (await gitlab.ListDiscussionsAsync(context.Project, iid, ct))
            .Select(d => (Discussion: d, Fingerprint: d.Notes.Count > 0 && d.Notes[0].Author?.Id == me.Id ? FingerprintOf(d.Notes[0].Body) : null))
            .Where(x => x.Fingerprint is not null)
            .GroupBy(x => x.Fingerprint!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Discussion, StringComparer.OrdinalIgnoreCase);

        int created = 0, reopened = 0, resolved = 0, skipped = 0;
        foreach (var (finding, path, line) in onChangedLines)
        {
            if (ours.TryGetValue(finding.Fingerprint.Value, out var discussion))
            {
                if (discussion.Notes[0].Resolved)
                {
                    await gitlab.ResolveDiscussionAsync(context.Project, iid, discussion.Id, resolved: false, ct);
                    reopened++;
                }

                continue;
            }

            if (created == MaxNewDiscussions)
            {
                skipped++;
                continue;
            }

            await gitlab.CreateDiscussionAsync(
                context.Project,
                iid,
                DiscussionBody(finding, result.AnalysisUrl),
                new DiffPosition(refs.BaseSha, refs.StartSha, refs.HeadSha, added[path].OldPath, path, line!.Value),
                ct);
            created++;
        }

        foreach (var (fingerprint, discussion) in ours)
        {
            if (!isNew.Contains(fingerprint) && discussion.Notes[0] is { Resolvable: true, Resolved: false })
            {
                await gitlab.ResolveDiscussionAsync(context.Project, iid, discussion.Id, resolved: true, ct);
                resolved++;
            }
        }

        output.WriteLine(
            $"GitLab: {created} new comment(s) on the changed lines of merge request !{iid}"
            + (reopened > 0 ? $", {reopened} reopened" : string.Empty)
            + (resolved > 0 ? $", {resolved} resolved (no longer new)" : string.Empty)
            + (skipped > 0 ? $"; {skipped} more only in the summary" : string.Empty)
            + ".");
    }

    /// <summary>The first line of the finding that the merge request adds, if any.</summary>
    private static int? AddedLine(Finding finding, string prefix, Dictionary<string, (string OldPath, HashSet<int> Lines)> added)
    {
        if (finding.Location.StartLine is not { } start || !added.TryGetValue(prefix + finding.Location.FilePath, out var file))
        {
            return null;
        }

        var end = Math.Max(start, finding.Location.EndLine ?? start);
        for (var line = start; line <= end; line++)
        {
            if (file.Lines.Contains(line))
            {
                return line;
            }
        }

        return null;
    }

    internal static string DiscussionBody(Finding finding, Uri? analysisUrl)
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

        return
            $"{FindingMarker}{finding.Fingerprint.Value.ToLowerInvariant()} -->\n"
            + $"{Markdown.Icon(finding.Severity)} **{finding.Severity}** · {Markdown.Code(finding.RuleId)}\n\n"
            + $"{Markdown.Escape(Truncate(finding.Message, 1000))}\n"
            + (links.Count > 0 ? "\n" + string.Join(" · ", links) + "\n" : string.Empty);
    }

    /// <summary>The fingerprint in a discussion the CLI started; null for any other text.</summary>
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

    private static bool SameCommit(string a, string b) =>
        a.Length >= 7 && b.Length >= 7
        && (a.StartsWith(b, StringComparison.OrdinalIgnoreCase) || b.StartsWith(a, StringComparison.OrdinalIgnoreCase));

    private static void Warn(TextWriter error, string what, GitLabException ex)
    {
        error.WriteLine($"warning: GitLab: {what}. {ex.Message}");
        if (ex.StatusCode is 401 or 403 or 404)
        {
            error.WriteLine(
                $"warning: GitLab: ${GitLabContext.TokenVariable} needs the `api` scope and at least the Developer role on the project; "
                + "the exit code still reports the gate.");
        }
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";

    private static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;
}
