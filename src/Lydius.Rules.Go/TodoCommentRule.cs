using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Comments with TODO or FIXME.
/// </summary>
[LydiusRule(
    "go/todo-comment",
    FindingKind.Sast,
    "TODO or FIXME comment",
    Severity.Info,
    "Comments with TODO or FIXME.",
    HelpUri = "https://cwe.mitre.org/data/definitions/546.html",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed partial class TodoCommentRule() : GoNodeRule("comment")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        Mark().Match(node.Text) is { Success: true } match ? At(node, $"A {match.Value} is left. Do it, or make an issue of it.") : null;

    [GeneratedRegex(@"\b(TODO|FIXME)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Mark();
}
