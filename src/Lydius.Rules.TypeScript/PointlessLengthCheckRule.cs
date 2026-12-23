using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>list.length &gt;= 0</c> is always true, <c>list.length &lt; 0</c> never.
/// </summary>
[LydiusRule(
    "typescript/pointless-length-check",
    FindingKind.Sast,
    "Length compared with something it always is",
    Severity.Medium,
    "list.length >= 0 is always true, list.length < 0 never.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3981",
    Group = "Reliability")]
public sealed class PointlessLengthCheckRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("left") is { Kind: "member_expression" } left && left.Field("property")?.Text is "length" or "size" && node.Field("right") is { Kind: "number", Text: "0" } && Ts.Op(node) is (">=" or "<") and var op)
        {
            return At(node, op == ">=" ? "This is always true. Write > 0." : "This is never true. Write === 0.");
        }

        return null;
    }
}
