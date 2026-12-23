using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a &amp;&amp; a.b</c>, which is <c>a?.b</c>, for conditions.
/// </summary>
[LydiusRule(
    "typescript/optional-chain",
    FindingKind.Sast,
    "Check that ?. does",
    Severity.Info,
    "a && a.b, which is a?.b, for conditions.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6582",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class OptionalChainRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "&&" && node.Field("left") is { Kind: "identifier" or "member_expression" } left && node.Field("right") is { } right && First(right) is { } start && Ts.Same(start.Field("object"), left) && start.Field("optional_chain") is null
            && (node.Parent is { Kind: "parenthesized_expression", Parent.Kind: "if_statement" or "while_statement" } || node.Parent is { Kind: "expression_statement" }) && right.Kind is "member_expression" or "call_expression"
            ? At(node, $"Write {left.Text}?.{start.Field("property")?.Text}.")
            : null;

    private static TsNode? First(TsNode node)
    {
        var current = node;
        while ((current.Field("object") ?? current.Field("function")) is { Kind: "member_expression" or "call_expression" } inner && !inner.Kind.Equals("identifier", StringComparison.Ordinal))
        {
            if (current.Kind == "member_expression" && current.Field("object")!.Kind == "member_expression" && Before(node, current))
            {
                return current;
            }

            current = inner;
        }

        return current.Kind == "member_expression" ? current : null;
    }

    private static bool Before(TsNode whole, TsNode member) => whole.Parent?.Field("left") is { } left && Ts.Same(member.Field("object"), left);
}
