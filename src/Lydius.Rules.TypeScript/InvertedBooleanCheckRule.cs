using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>!(a === b)</c>, which is <c>a !== b</c>.
/// </summary>
[LydiusRule(
    "typescript/inverted-boolean-check",
    FindingKind.Sast,
    "Negated comparison",
    Severity.Info,
    "!(a === b), which is a !== b.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1940",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class InvertedBooleanCheckRule() : TypeScriptNodeRule("unary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "!" && node.Field("argument") is { Kind: "parenthesized_expression" } argument && Ts.Inner(argument) is { Kind: "binary_expression" } inner && Ts.Op(inner) is "===" or "!==" or "==" or "!=" ? At(node, "Use the opposite operator.") : null;
}
