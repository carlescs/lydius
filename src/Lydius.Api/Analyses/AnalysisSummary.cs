using System.Globalization;
using System.Text;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Api.Analyses;

/// <summary>An issue as the summary lists it.</summary>
/// <param name="Triaged">New, but marked false positive or won't fix earlier on this branch: it does not count for the gate.</param>
internal sealed record SummaryIssue(Severity Severity, string RuleId, string FilePath, int? Line, string Message, bool Triaged = false);

/// <summary>What the summary describes: the gate, the comparison and the top new and fixed issues.</summary>
internal sealed record SummaryInput(
    GateStatus Gate,
    string GateReason,
    string? BaselineBranch,
    string? BaselineCommitSha,
    int NewIssues,
    int ExistingIssues,
    int FixedIssues,
    IReadOnlyList<SummaryIssue> TopNew,
    IReadOnlyList<SummaryIssue> TopFixed,
    Uri? AnalysisUrl);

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
                $"Compared with {Code(input.BaselineBranch)} @ {Code(Short(input.BaselineCommitSha))}: **{input.NewIssues} new**, {input.ExistingIssues} existing, {input.FixedIssues} fixed.\n");
            AppendTable(md, "New issues", input.TopNew, input.NewIssues, collapsed: false);
            AppendTable(md, "Fixed issues", input.TopFixed, input.FixedIssues, collapsed: true);
        }

        if (input.AnalysisUrl is not null)
        {
            md.Append(CultureInfo.InvariantCulture, $"\n[Open the analysis in Lydius]({input.AnalysisUrl.AbsoluteUri})\n");
        }

        return md.ToString();
    }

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
                $"| {Icon(issue.Severity)} {issue.Severity} | {Code(issue.RuleId)} | {Code(location)} | {Escape(Truncate(issue.Message))}{(issue.Triaged ? " _(triaged: not counted)_" : string.Empty)} |\n");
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

    private static string Icon(Severity severity) => severity switch
    {
        Severity.Critical => "🔴",
        Severity.High => "🟠",
        Severity.Medium => "🟡",
        Severity.Low => "🔵",
        _ => "⚪",
    };

    /// <summary>Plain text in Markdown: no formatting, links, HTML, table breaks or @-mentions.</summary>
    internal static string Escape(string text)
    {
        var sb = new StringBuilder(text.Length + 16);
        foreach (var c in text)
        {
            switch (c)
            {
                case '\r' or '\n' or '\t':
                    sb.Append(' ');
                    break;
                case '<':
                    sb.Append("&lt;");
                    break;
                case '>':
                    sb.Append("&gt;");
                    break;
                case '&':
                    sb.Append("&amp;");
                    break;
                case '@':
                    sb.Append("@​"); // breaks @-mentions and team mentions
                    break;
                case '\\' or '`' or '*' or '_' or '[' or ']' or '!' or '|' or '#' or '~':
                    sb.Append('\\').Append(c);
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }

    /// <summary>A code span for identifiers and paths: backticks and line breaks can't end it early.</summary>
    internal static string Code(string text) =>
        "`" + text.Replace('`', '\'').Replace('\n', ' ').Replace('\r', ' ').Replace("|", "\\|", StringComparison.Ordinal) + "`";

    private static string Truncate(string message) =>
        message.Length <= MaxMessageLength ? message : message[..(MaxMessageLength - 1)] + "…";

    private static string Short(string? sha) => sha is { Length: > 7 } ? sha[..7] : sha ?? "?";
}
