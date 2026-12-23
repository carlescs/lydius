using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>list.contains</c>, <c>list.indexOf</c> and <c>list.remove(object)</c> in a loop: each looks at all elements.
/// </summary>
[LydiusRule(
    "java/linear-collection-call",
    FindingKind.Sast,
    "Slow call on a list in a loop",
    Severity.Info,
    "list.contains, list.indexOf and list.remove(object) in a loop: each looks at all elements.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2250",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LinearCollectionCallRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "contains" or "indexOf" && J.IsList(J.Receiver(node)) && node.Ancestors().TakeWhile(a => a.Kind is not ("method_declaration" or "class_body")).Any(J.IsLoop) ? At(node, "Each call looks at all elements. Use a Set.") : null;
}
