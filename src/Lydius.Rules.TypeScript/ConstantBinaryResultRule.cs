using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Comparisons with a new object, array or function, and <c>??</c>, <c>||</c> or <c>&amp;&amp;</c> after a value that
/// is never (or always) missing.
/// </summary>
[LydiusRule(
    "typescript/constant-binary-result",
    FindingKind.Sast,
    "Comparison or default that always gives the same",
    Severity.Medium,
    "Comparisons with a new object, array or function, and ??, || or && after a value that is never (or always) missing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6638",
    Group = "Reliability")]
public sealed class ConstantBinaryResultRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { } left && node.Field("right") is { } right && Ts.Op(node) switch
        {
            "===" or "==" or "!==" or "!=" => IsNew(right) && !(Ts.Op(node) is "==" or "!=" && right.Kind == "array") || IsNew(left),
            "??" => Ts.Inner(left).Kind is "object" or "array" or "string" or "number" or "template_string" or "arrow_function" or "binary_expression" && !(Ts.Inner(left).Kind == "binary_expression" && Ts.Op(Ts.Inner(left)) is "??" or "||" or "&&"),
            "||" or "&&" => Ts.Inner(left).Kind is "object" or "array" or "arrow_function" or "new_expression",
            _ => false,
        } ? At(node, "The result never changes. Check the operator and what is compared.") : null;

    private static bool IsNew(TsNode node) => Ts.Inner(node).Kind is "object" or "array" or "arrow_function" or "function_expression" or "class" or "new_expression" or "regex";
}
