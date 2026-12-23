using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Math.clamp(value, max, min)</c> with a minimum above the maximum: it throws.
/// </summary>
[LydiusRule(
    "java/clamp-range",
    FindingKind.Sast,
    "Math.clamp with the range the wrong way",
    Severity.High,
    "Math.clamp(value, max, min) with a minimum above the maximum: it throws.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6913",
    Group = "Reliability")]
public sealed class ClampRangeRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.lang.Math", "clamp") && J.Args(node) is [_, { } minimum, { } maximum] && J.Integer(minimum) is { } low && J.Integer(maximum) is { } high && low >= high ? At(node, "The smallest value must come before the largest.") : null;
}
