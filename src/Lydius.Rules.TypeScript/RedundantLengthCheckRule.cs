using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.length &gt; 0 &amp;&amp; a.some(…)</c>: <c>some</c> is already false for an empty array.
/// </summary>
[LydiusRule(
    "typescript/redundant-length-check",
    FindingKind.Sast,
    "Length checked before some or every",
    Severity.Info,
    "a.length > 0 && a.some(…): some is already false for an empty array.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7745",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantLengthCheckRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Op(node) is ("&&" or "||") and var op && node.Field("left") is { Kind: "binary_expression" } check && node.Field("right") is { Kind: "call_expression" } call && Calls.CalleeName(call) == (op == "&&" ? "some" : "every") && check.Field("right")?.Text == "0" && (op == "&&" ? Ts.Op(check) is ">" or "!==" or "!=" : Ts.Op(check) is "===" or "==") && check.Field("left") is { Kind: "member_expression" } length && length.Field("property")?.Text == "length" && Ts.Same(length.Field("object"), Calls.Receiver(call)))
        {
            return At(check, "some is already false, and every true, for an empty array. Remove this.");
        }

        return null;
    }
}
