using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Random().nextInt()</c>, and <c>Random</c> objects created in a method that uses them once.
/// </summary>
[LydiusRule(
    "java/random-not-reused",
    FindingKind.Sast,
    "Random created for one number",
    Severity.Low,
    "new Random().nextInt(), and Random objects created in a method that uses them once.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2119",
    Group = "Reliability")]
public sealed class RandomNotReusedRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "java.util.Random", "java.security.SecureRandom") && J.Args(node).Count == 0 && node.Parent is { Kind: "method_invocation" } call && node.Equals(J.Receiver(call)) ? At(node, "Each new one may repeat the numbers of the last, and costs time. Keep one in a field.") : null;
}
