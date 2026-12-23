using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Variables, parameters and assignments that take the name <c>undefined</c>, <c>NaN</c>, <c>Infinity</c>,
/// <c>eval</c> or <c>arguments</c>.
/// </summary>
[LydiusRule(
    "typescript/reserved-name-bound",
    FindingKind.Sast,
    "Variable named undefined, NaN or arguments",
    Severity.Medium,
    "Variables, parameters and assignments that take the name undefined, NaN, Infinity, eval or arguments.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2137",
    Group = "Reliability")]
public sealed class ReservedNameBoundRule() : TypeScriptNodeRule("identifier", "undefined")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Text is "undefined" or "NaN" or "Infinity" or "eval" or "arguments" && node.Parent is { } parent
            && (parent.Kind == "variable_declarator" && node.Equals(parent.Field("name")) || parent.Kind is "required_parameter" or "optional_parameter" && node.Equals(parent.Field("pattern")) || parent.Kind is "formal_parameters" or "catch_clause" || parent.Kind == "assignment_expression" && node.Equals(parent.Field("left")))
            ? At(node, $"{node.Text} has a meaning of its own in JavaScript. Use another name.")
            : null;
}
