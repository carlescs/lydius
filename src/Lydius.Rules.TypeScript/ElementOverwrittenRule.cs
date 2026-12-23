using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// The same index or key set by two statements in a row: the first value is lost.
/// </summary>
[LydiusRule(
    "typescript/element-overwritten",
    FindingKind.Sast,
    "Element written twice in a row",
    Severity.Medium,
    "The same index or key set by two statements in a row: the first value is lost.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4143",
    Group = "Reliability")]
public sealed class ElementOverwrittenRule() : TypeScriptNodeRule("expression_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Target(node) is { } target && Ts.Sibling(node, -1) is { } before && Target(before) == target && node.NamedChildren.First().Field("right")?.Text.Contains(target, StringComparison.Ordinal) != true
            ? At(node, "The statement before sets the same element, and its value is lost. Fix the index, or remove one.")
            : null;

    private static string? Target(TsNode statement) => statement.NamedChildren.FirstOrDefault() switch
    {
        { Kind: "assignment_expression" } assignment when assignment.Field("left") is { Kind: "subscript_expression" } left && Ts.IsPure(left) => left.Text,
        { Kind: "call_expression" } call when call.Field("function") is { Kind: "member_expression" } callee && callee.Field("property")?.Text == "set" && callee.Field("object") is { Kind: "identifier" } map
            && Ts.Args(call) is [var key, _] && Ts.IsLiteral(key) && call.Tree.Nodes("variable_declarator").Any(d => d.Field("name")?.Text == map.Text && d.Field("value")?.Text.StartsWith("new Map", StringComparison.Ordinal) == true) => $"{map.Text}.{key.Text}",
        _ => null,
    };
}
