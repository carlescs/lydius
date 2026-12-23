using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Overrides in the same file of a <c>synchronized</c> method that are not synchronized.
/// </summary>
[LydiusRule(
    "java/synchronized-dropped-in-override",
    FindingKind.Sast,
    "Override that drops synchronized",
    Severity.Medium,
    "Overrides in the same file of a synchronized method that are not synchronized.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3551",
    Group = "Reliability")]
public sealed class SynchronizedDroppedInOverrideRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "synchronized") && !J.Has(node, "static") && J.Owner(node) is { } type && J.Simple(J.Superclass(type)) is { Length: > 0 } parent && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == parent) is { } declared && J.MethodNamed(declared, node.Field("name")!.Text, J.Parameters(node).Count) is { } overridden && J.Has(overridden, "synchronized") && !node.Descendants("synchronized_statement").Any() ? At(node.Field("name")!, "The method it overrides is synchronized. Make this one so too.") : null;
}
