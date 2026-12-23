using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Comments that mark unfinished work.
/// </summary>
[LydiusRule(
    "typescript/todo-comment",
    FindingKind.Sast,
    "TODO or FIXME comment",
    Severity.Info,
    "Comments that mark unfinished work.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1135",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TodoCommentRule() : TypeScriptNodeRule("comment")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regex.IsMatch(node.Text, @"\b(TODO|FIXME)\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) ? At(node, "Finish this, or put it in the issue tracker.") : null;
}
