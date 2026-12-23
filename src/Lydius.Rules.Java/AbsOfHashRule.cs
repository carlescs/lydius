using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Math.abs(x.hashCode())</c> and <c>Math.abs(random.nextInt())</c>: the absolute value of <c>MIN_VALUE</c> is
/// negative.
/// </summary>
[LydiusRule(
    "java/abs-of-hash",
    FindingKind.Sast,
    "Math.abs of a hash code or random number",
    Severity.Medium,
    "Math.abs(x.hashCode()) and Math.abs(random.nextInt()): the absolute value of MIN_VALUE is negative.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2676",
    Group = "Reliability")]
public sealed class AbsOfHashRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.lang.Math", "abs") && J.Args(node) is [{ Kind: "method_invocation" } value] && (J.Name(value) == "hashCode" || J.Name(value) is "nextInt" or "nextLong" && J.Args(value).Count == 0) ? At(node, "For MIN_VALUE this is negative. Use Math.floorMod, or nextInt(bound).") : null;
}
