using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a == true</c>, <c>!true</c>, <c>a &amp;&amp; true</c>, <c>a ? true : false</c>… (<c>===</c> is left out, as it
/// also tests the type).
/// </summary>
[LydiusRule(
    "typescript/boolean-literal-comparison",
    FindingKind.Sast,
    "Comparison with true or false",
    Severity.Info,
    "a == true, !true, a && true, a ? true : false… (=== is left out, as it also tests the type).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1125",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class BooleanLiteralComparisonRule() : TypeScriptNodeRule("binary_expression", "unary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "unary_expression")
        {
            return Ts.Op(node) == "!" && node.Field("argument") is { Kind: "true" or "false" } ? At(node, "Write the other value.") : null;
        }

        return Ts.Op(node) is "==" or "!=" or "&&" or "||" && (node.Field("right") is { Kind: "true" or "false" } right && (right.Kind == "true" || Ts.Op(node) is "==" or "!=") && Ts.Op(node) != "||" || node.Field("left") is { Kind: "true" or "false" }) ? At(node, "The literal adds nothing. Use the value itself, or !value.") : null;
    }
}
