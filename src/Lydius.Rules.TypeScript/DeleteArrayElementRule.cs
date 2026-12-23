using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>delete list[0]</c> leaves a hole and keeps the length.
/// </summary>
[LydiusRule(
    "typescript/delete-array-element",
    FindingKind.Sast,
    "delete on an array element",
    Severity.Medium,
    "delete list[0] leaves a hole and keeps the length.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2870",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class DeleteArrayElementRule() : TypeScriptNodeRule("unary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "delete" && node.Field("argument") is { Kind: "subscript_expression" } element && element.Field("index") is { } index && (index.Kind == "number" || IsArray(element.Field("object"))) ? At(node, "This leaves a hole and keeps the length. Use splice().") : null;

    private static bool IsArray(TsNode? list) => list is { Kind: "identifier" } && list.Tree.Nodes("variable_declarator").Where(d => d.Field("name")?.Text == list.Text).ToList() is [{ } only] && (only.Field("value")?.Kind == "array" || only.Field("type")?.Text.EndsWith("[]", StringComparison.Ordinal) == true);
}
