using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>typeof x === 'undefned'</c>, <c>'array'</c>, <c>'null'</c>…: never true.
/// </summary>
[LydiusRule(
    "typescript/invalid-typeof",
    FindingKind.Sast,
    "typeof compared with a text it never gives",
    Severity.High,
    "typeof x === 'undefned', 'array', 'null'…: never true.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4125",
    Group = "Reliability")]
public sealed class InvalidTypeofRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Op(node) is "===" or "==" or "!==" or "!=" && Compared(node) is { Kind: "string" } text
            && TsSyntaxTree.StringValue(text) is not ("undefined" or "object" or "boolean" or "number" or "string" or "function" or "symbol" or "bigint" or "unknown"))
        {
            return At(text, "typeof never gives this. It is one of undefined, object, boolean, number, string, function, symbol or bigint.");
        }

        return null;
    }

    private static bool IsTypeof(TsNode? node) => node is { Kind: "unary_expression" } && Ts.Op(node) == "typeof";

    /// <summary>What a <c>typeof</c> on either side is compared with.</summary>
    private static TsNode? Compared(TsNode node)
    {
        if (IsTypeof(node.Field("left")))
        {
            return node.Field("right");
        }

        return IsTypeof(node.Field("right")) ? node.Field("left") : null;
    }
}
