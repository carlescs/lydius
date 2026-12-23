using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Assignments of a variable or property to itself.
/// </summary>
[LydiusRule(
    "typescript/self-assignment",
    FindingKind.Sast,
    "Variable assigned to itself",
    Severity.Medium,
    "Assignments of a variable or property to itself.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1656",
    Group = "Reliability")]
public sealed class SelfAssignmentRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { } left && Ts.Same(left, node.Field("right")) && Ts.IsPure(left) && left.Kind is "identifier" or "member_expression" or "subscript_expression" && !left.Text.EndsWith("location.href", StringComparison.Ordinal)
            ? At(node, "This changes nothing. Assign what was meant, or remove it.")
            : null;
}
