using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(int) (random.nextDouble() * 10)</c>, which <c>nextInt(10)</c> does.
/// </summary>
[LydiusRule(
    "java/random-double-as-int",
    FindingKind.Sast,
    "Whole random number from a fraction",
    Severity.Info,
    "(int) (random.nextDouble() * 10), which nextInt(10) does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2140",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RandomDoubleAsIntRule() : JavaNodeRule("cast_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Text is "int" or "long" && J.Inner(node.Field("value")!) is { Kind: "binary_expression" } product && J.Op(product) == "*" && (IsFraction(product.Field("left")) || IsFraction(product.Field("right"))) ? At(node, "Use random.nextInt(bound), which is also evenly spread.") : null;

    private static bool IsFraction(JavaNode? node) => node is not null && J.Name(node) is "nextDouble" or "nextFloat" && J.Args(node!).Count == 0;
}
