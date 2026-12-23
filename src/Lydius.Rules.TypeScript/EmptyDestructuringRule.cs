using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const {} = a</c> and <c>function f({})</c>: usually a default value was meant.
/// </summary>
[LydiusRule(
    "typescript/empty-destructuring",
    FindingKind.Sast,
    "Destructuring that takes nothing",
    Severity.Low,
    "const {} = a and function f({}): usually a default value was meant.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3799",
    Group = "Reliability")]
public sealed class EmptyDestructuringRule() : TypeScriptNodeRule("object_pattern", "array_pattern")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        !node.NamedChildren.Any() && node.Parent is { Kind: "variable_declarator" or "required_parameter" or "pair_pattern" or "assignment_pattern" or "object_assignment_pattern" or "formal_parameters" } ? At(node, "This takes nothing out. Write = {} for a default value, or name what you need.") : null;
}
