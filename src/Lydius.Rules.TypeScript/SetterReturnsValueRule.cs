using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>set</c> accessors with <c>return value;</c>: nobody ever gets it.
/// </summary>
[LydiusRule(
    "typescript/setter-returns-value",
    FindingKind.Sast,
    "Setter that returns a value",
    Severity.Low,
    "set accessors with return value;: nobody ever gets it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2432",
    Group = "Reliability")]
public sealed class SetterReturnsValueRule() : TypeScriptNodeRule("return_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.Any(c => c.Kind != "comment") && Calls.EnclosingFunction(node) is { Kind: "method_definition" } method && method.Children.Any(c => c.Kind == "set") ? At(node, "An assignment ignores what its setter returns. Return nothing.") : null;
}
