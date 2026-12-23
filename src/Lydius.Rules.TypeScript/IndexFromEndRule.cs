using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a[a.length - 1]</c>, where <c>a.at(-1)</c> says it once.
/// </summary>
[LydiusRule(
    "typescript/index-from-end",
    FindingKind.Sast,
    "Last element by its length",
    Severity.Info,
    "a[a.length - 1], where a.at(-1) says it once.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7755",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class IndexFromEndRule() : TypeScriptNodeRule("subscript_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("index") is { Kind: "binary_expression" } index && Ts.Op(index) == "-" && index.Field("right") is { Kind: "number" } offset && index.Field("left") is { Kind: "member_expression" } length && length.Field("property")?.Text == "length" && Ts.Same(length.Field("object"), node.Field("object")) && !Ts.IsWritten(node) && !IsTarget(node) ? At(node, $"Write {node.Field("object")!.Text}.at(-{offset.Text}).") : null;

    private static bool IsTarget(TsNode node) => node.Parent is { Kind: "assignment_expression" or "augmented_assignment_expression" } assignment && assignment.Field("left")?.Equals(node) == true
        || node.Parent?.Kind is "update_expression" or "non_null_expression" || node.Parent is { Kind: "unary_expression" } unary && Ts.Op(unary) == "delete";
}
