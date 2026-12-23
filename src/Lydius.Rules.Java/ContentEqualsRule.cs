using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.equals(builder)</c> is always false.
/// </summary>
[LydiusRule(
    "java/content-equals",
    FindingKind.Sast,
    "Text compared with a StringBuilder",
    Severity.Medium,
    "text.equals(builder) is always false.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9394",
    Group = "Reliability")]
public sealed class ContentEqualsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "equals" && J.Args(node) is [{ } other] && (J.IsString(J.Receiver(node)) && (J.IsBuilder(other) || J.Is(other, "java.lang.CharSequence")) || J.IsBuilder(J.Receiver(node))) ? At(node, "Different types are never equal. Use contentEquals.") : null;
}
