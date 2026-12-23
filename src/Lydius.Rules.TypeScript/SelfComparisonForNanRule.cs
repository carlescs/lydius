using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>x !== x</c>, a trick to find <c>NaN</c>.
/// </summary>
[LydiusRule(
    "typescript/self-comparison-for-nan",
    FindingKind.Sast,
    "Variable compared with itself",
    Severity.Low,
    "x !== x, a trick to find NaN.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6679",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class SelfComparisonForNanRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is "!==" or "!=" && node.Field("left") is { Kind: "identifier" or "member_expression" } left && Ts.Same(left, node.Field("right")) && Ts.IsPure(left) ? At(node, "Write Number.isNaN(x), which says what this is for.") : null;
}
