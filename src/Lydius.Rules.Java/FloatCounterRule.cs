using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>++</c> on a <c>float</c> or <c>double</c>.
/// </summary>
[LydiusRule(
    "java/float-counter",
    FindingKind.Sast,
    "Decimal number counted up",
    Severity.Low,
    "++ on a float or double.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8346",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class FloatCounterRule() : JavaNodeRule("update_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { } name && J.Primitive(name) is "float" or "double" ? At(node, "Large values do not change by 1. Count with an int or long.") : null;
}
