using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Comments with <c>TODO</c> or <c>FIXME</c>.
/// </summary>
[LydiusRule(
    "java/todo-comment",
    FindingKind.Sast,
    "TODO or FIXME comment",
    Severity.Info,
    "Comments with TODO or FIXME.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1134",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TodoCommentRule() : JavaNodeRule("line_comment", "block_comment")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regex.Match(node.Text, @"\b(TODO|FIXME)\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) is { Success: true } match ? At(node, $"A {match.Value} is left. Do it, or make an issue of it.") : null;
}
