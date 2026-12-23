using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>++</c> and <c>--</c> in arguments or next to other operators.
/// </summary>
[LydiusRule(
    "typescript/increment-in-expression",
    FindingKind.Sast,
    "++ or -- inside another expression",
    Severity.Info,
    "++ and -- in arguments or next to other operators.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-881",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class IncrementInExpressionRule() : TypeScriptNodeRule("update_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind is "arguments" or "binary_expression" ? At(node, "Put this on a line of its own.") : null;
}
