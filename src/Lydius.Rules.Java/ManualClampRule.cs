using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Math.max(low, Math.min(high, x))</c>, which <c>Math.clamp</c> does since Java 21.
/// </summary>
[LydiusRule(
    "java/manual-clamp",
    FindingKind.Sast,
    "Value kept in a range by hand",
    Severity.Info,
    "Math.max(low, Math.min(high, x)), which Math.clamp does since Java 21.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6885",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ManualClampRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Receiver(node)?.Text == "Math" && J.Name(node) is ("max" or "min") and var name && J.Args(node).Any(a => J.Receiver(a)?.Text == "Math" && J.Name(a) == (name == "max" ? "min" : "max")) ? At(node, "Since Java 21: Math.clamp(value, low, high).") : null;
}
