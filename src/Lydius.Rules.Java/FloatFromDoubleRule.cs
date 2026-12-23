using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(float) 1.5</c>, which <c>1.5f</c> says.
/// </summary>
[LydiusRule(
    "java/float-from-double",
    FindingKind.Sast,
    "Double cast to float",
    Severity.Info,
    "(float) 1.5, which 1.5f says.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9386",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FloatFromDoubleRule() : JavaNodeRule("cast_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Text == "float" && node.Field("value") is { Kind: "decimal_floating_point_literal" } ? At(node, "Write 1.5f.") : null;
}
