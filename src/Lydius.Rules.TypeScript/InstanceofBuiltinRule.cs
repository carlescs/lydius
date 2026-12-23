using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a instanceof Array</c> is false for arrays of another frame, and <c>'a' instanceof String</c> is always false.
/// </summary>
[LydiusRule(
    "typescript/instanceof-builtin",
    FindingKind.Sast,
    "instanceof with a built-in type",
    Severity.Low,
    "a instanceof Array is false for arrays of another frame, and 'a' instanceof String is always false.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7732",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class InstanceofBuiltinRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Op(node) == "instanceof" && node.Field("right") is { Kind: "identifier", Text: "Array" or "String" or "Number" or "Boolean" or "BigInt" or "Symbol" or "Function" } type)
        {
            return At(node, type.Text == "Array" ? "It is false for arrays of another frame. Use Array.isArray." : $"It is false for plain values. Use typeof … === '{type.Text.ToLowerInvariant()}'.");
        }

        return null;
    }
}
