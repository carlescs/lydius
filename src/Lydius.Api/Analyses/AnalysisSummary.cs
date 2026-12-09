using System.Globalization;
using System.Text;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using static Lydius.Core.Text.Markdown;

namespace Lydius.Api.Analyses;

/// <summary>An issue as the summary lists it.</summary>
internal sealed record SummaryIssue(Severity Severity, string RuleId, string FilePath, int? Line, string Message);

/// <summary>A file with coverable lines that changed and are not covered, and which (as ranges, "12–18, 40").</summary>
internal sealed record UncoveredNewCode(string FilePath, int Lines, string Ranges);

/// <summary>What the summary describes: the gate, the comparison, the top new and fixed issues and the coverage.</summary>
internal sealed record SummaryInput(
    GateStatus Gate,
    string GateReason,
    string? BaselineBranch,
    string? BaselineCommitSha,
    int NewIssues,
    int ExistingIssues,
    int FixedIssues,
    int DismissedIssues,
    IReadOnlyList<SummaryIssue> TopNew,
    IReadOnlyList<SummaryIssue> TopFixed,
    Uri? AnalysisUrl,
    CoverageTotals? Coverage = null,
    IReadOnlyList<UncoveredNewCode>? UncoveredNewCode = null);

/// <summary>
/// The Markdown summary of an analysis, for a pull request comment or check run (GitHub-flavored).
/// Text from findings is escaped: it comes from the scanned code and must not render as links, HTML or @-mentions.
/// </summary>
internal static class AnalysisSummary
{
    public const int MaxRows = 25;
    private const int MaxMessageLength = 300;

    public static string Build(SummaryInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var md = new StringBuilder();
        var passed = input.Gate == GateStatus.Passed;
        md.Append(CultureInfo.InvariantCulture, $"### {(passed ? "✅" : "❌")} Lydius quality gate: {(passed ? "passed" : "failed")}\n\n");
        md.Append(Escape(input.GateReason)).Append("\n\n");

        if (input.BaselineBranch is null)
        {
            md.Append(CultureInfo.InvariantCulture, $"First analysis of this project: its {input.ExistingIssues} issue(s) are the baseline. Later analyses report what changes.\n");
        }
        else
        {
            md.Append(CultureInfo.InvariantCulture,
                $"Compared with {Code(input.BaselineBranch)} @ {Code(Short(input.BaselineCommitSha))}: **{input.NewIssues} new**, {input.ExistingIssues} existing, {input.FixedIssues} fixed{Dismissed(input.DismissedIssues)}.\n");
            AppendTable(md, "New issues", input.TopNew, input.NewIssues, collapsed: false);
            AppendTable(md, "Fixed issues", input.TopFixed, input.FixedIssues, collapsed: true);
        }

        if (input.Coverage is { } coverage)
        {
            AppendCoverage(md, coverage, input.UncoveredNewCode ?? []);
        }

        if (input.AnalysisUrl is not null)
        {
            md.Append(CultureInfo.InvariantCulture, $"\n[Open the analysis in Lydius]({input.AnalysisUrl.AbsoluteUri})\n");
        }

        return md.ToString();
    }

    /// <summary>Overall and new-code coverage, and the files whose changed lines are not covered (ADR 0048).</summary>
    private static void AppendCoverage(StringBuilder md, CoverageTotals coverage, IReadOnlyList<UncoveredNewCode> uncovered)
    {
        md.Append(CultureInfo.InvariantCulture,
            $"\nCoverage: **{CoverageTotals.Format(coverage.LinePercent)}** of {coverage.CoverableLines:N0} lines");
        if (coverage.Branches > 0)
        {
            md.Append(CultureInfo.InvariantCulture, $", {CoverageTotals.Format(coverage.BranchPercent)} of {coverage.Branches:N0} branches");
        }

        if (coverage.NewCoverableLines is { } newLines)
        {
            md.Append(newLines == 0
                ? "; no coverable lines changed"
                : string.Create(CultureInfo.InvariantCulture, $"; new code: **{CoverageTotals.Format(coverage.NewLinePercent)}** of {newLines:N0} lines"));
        }

        md.Append(".\n");
        var total = uncovered.Sum(u => u.Lines);
        if (total == 0)
        {
            return;
        }

        md.Append(CultureInfo.InvariantCulture, $"\n<details><summary>Changed lines not covered by tests ({total})</summary>\n\n");
        md.Append("| File | Lines |\n| --- | --- |\n");
        foreach (var file in uncovered.Take(MaxRows))
        {
            md.Append(CultureInfo.InvariantCulture, $"| {Code(file.FilePath)} | {Escape(file.Ranges)} |\n");
        }

        if (uncovered.Count > MaxRows)
        {
            md.Append(CultureInfo.InvariantCulture, $"\n_…and {uncovered.Count - MaxRows} more files._\n");
        }

        md.Append("\n</details>\n");
    }

    /// <summary>Dismissed issues are not counted as new or existing (ADR 0033); the summary says how many there are.</summary>
    private static string Dismissed(int count) =>
        count == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $" ({count} dismissed, not counted)");

    private static void AppendTable(StringBuilder md, string title, IReadOnlyList<SummaryIssue> issues, int total, bool collapsed)
    {
        if (total == 0)
        {
            return;
        }

        md.Append('\n');
        md.Append(collapsed
            ? $"<details><summary>{title} ({total})</summary>\n\n"
            : $"#### {title} ({total})\n\n");
        md.Append("| Severity | Rule | Location | Message |\n| --- | --- | --- | --- |\n");
        foreach (var issue in issues.Take(MaxRows))
        {
            var location = issue.Line is { } line ? $"{issue.FilePath}:{line}" : issue.FilePath;
            md.Append(CultureInfo.InvariantCulture,
                $"| {Icon(issue.Severity)} {issue.Severity} | {Code(issue.RuleId)} | {Code(location)} | {Escape(Truncate(issue.Message))} |\n");
        }

        if (total > Math.Min(issues.Count, MaxRows))
        {
            md.Append(CultureInfo.InvariantCulture, $"\n_…and {total - Math.Min(issues.Count, MaxRows)} more._\n");
        }

        if (collapsed)
        {
            md.Append("\n</details>\n");
        }
    }

    private static string Truncate(string message) =>
        message.Length <= MaxMessageLength ? message : message[..(MaxMessageLength - 1)] + "…";

    private static string Short(string? sha) => sha is { Length: > 7 } ? sha[..7] : sha ?? "?";
}
