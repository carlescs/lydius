using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Blocks of <c>if</c>, <c>else</c>, loops, <c>try</c>, <c>finally</c> and <c>switch</c> without statements or a
/// comment.
/// </summary>
[LydiusRule(
    "typescript/empty-block",
    FindingKind.Sast,
    "Empty block",
    Severity.Low,
    "Blocks of if, else, loops, try, finally and switch without statements or a comment.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-108",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyBlockRule() : TypeScriptNodeRule("statement_block", "switch_body")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: not ("catch_clause" or "program" or "statement_block") } parent && !Calls.IsFunction(parent) && parent.Kind != "class_static_block" && !node.NamedChildren.Any() ? At(node, "Nothing happens here. Fill it, remove it, or say why in a comment.") : null;
}
