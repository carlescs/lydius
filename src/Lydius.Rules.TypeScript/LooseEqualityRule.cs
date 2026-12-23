using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>==</c> and <c>!=</c>, which convert their operands first (comparisons with <c>null</c>, which also match
/// <c>undefined</c>, are left out).
/// </summary>
[LydiusRule(
    "typescript/loose-equality",
    FindingKind.Sast,
    "== instead of ===",
    Severity.Low,
    "== and !=, which convert their operands first (comparisons with null, which also match undefined, are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1440",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class LooseEqualityRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is ("==" or "!=") and var op && node.Field("left") is { } left && node.Field("right") is { } right && !Ts.IsNullish(left) && !Ts.IsNullish(right) && !(left.Kind == "unary_expression" && Ts.Op(left) == "typeof") && !(Ts.IsLiteral(left) && Ts.IsLiteral(right))
            ? At(node, $"{op} converts the values first: '' == 0 is true. Write {op}=.")
            : null;
}
