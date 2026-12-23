using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>} if (…)</c> on one line: an <c>else</c> may be missing.
/// </summary>
[LydiusRule(
    "typescript/joined-conditionals",
    FindingKind.Sast,
    "if on the line where another ends",
    Severity.Medium,
    "} if (…) on one line: an else may be missing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3972",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class JoinedConditionalsRule() : TypeScriptNodeRule("if_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind != "else_clause" && Ts.Sibling(node, -1) is { Kind: "if_statement" } before && before.EndLine == node.StartLine && before.EndLine > before.StartLine ? At(node, "Write else before it, or put it on a line of its own.") : null;
}
