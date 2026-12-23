using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a =+ 1</c> assigns 1: the operator is written the wrong way round.
/// </summary>
[LydiusRule(
    "typescript/reversed-operator",
    FindingKind.Sast,
    "=+ or =- instead of += or -=",
    Severity.High,
    "a =+ 1 assigns 1: the operator is written the wrong way round.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2757",
    Group = "Reliability")]
public sealed class ReversedOperatorRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("right") is { Kind: "unary_expression" } value && Ts.Op(value) is ("+" or "-" or "!") and var op && node.Field("left") is { } left && node.Tree.Text.AsSpan(left.EndIndex, value.StartIndex - left.EndIndex) is [.., '=']
            && value.Field("argument") is { } argument && argument.StartIndex > value.StartIndex + 1)
        {
            return At(node, op == "!" ? "Write != to compare, or = ! with the space before the !." : $"This assigns {value.Text}. Write {op}= to add or subtract.");
        }

        return null;
    }
}
