using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// An <c>if</c> without <c>else</c> whose only statement is another <c>if</c> without <c>else</c>.
/// </summary>
[LydiusRule(
    "typescript/collapsible-if",
    FindingKind.Sast,
    "Nested if that could be one",
    Severity.Low,
    "An if without else whose only statement is another if without else.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1066",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CollapsibleIfRule() : TypeScriptNodeRule("if_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("alternative") is null && Ts.Only(node.Field("consequence")) is { Kind: "if_statement" } inner && inner.Field("alternative") is null && !node.Field("consequence")!.NamedChildren.Any(c => c.Kind == "comment") ? At(inner, "Join the two conditions with &&.") : null;
}
