using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>!!value</c> and <c>Boolean(value)</c> in a condition or after <c>!</c>.
/// </summary>
[LydiusRule(
    "typescript/redundant-boolean-cast",
    FindingKind.Sast,
    "Conversion to boolean where it already is one",
    Severity.Info,
    "!!value and Boolean(value) in a condition or after !.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6509",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantBooleanCastRule() : TypeScriptNodeRule("unary_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if ((node.Kind == "unary_expression" ? Ts.Op(node) == "!" && node.Field("argument") is { Kind: "unary_expression" } inner && Ts.Op(inner) == "!" : Ts.Callee(node) == "Boolean" && Ts.Args(node).Count == 1)
            && (node.Parent is { Kind: "parenthesized_expression", Parent: { Kind: "if_statement" or "while_statement" or "do_statement" } } || node.Parent is { Kind: "ternary_expression" } choice && node.Equals(choice.Field("condition")) || node.Parent is { Kind: "unary_expression" } not && Ts.Op(not) == "!"))
        {
            return At(node, "The condition converts it anyway. Use the value itself.");
        }

        return null;
    }
}
