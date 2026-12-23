using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>list.addAll(list)</c>, <c>list.removeAll(list)</c> and <c>list.add(list)</c>.
/// </summary>
[LydiusRule(
    "java/collection-passed-to-itself",
    FindingKind.Sast,
    "Collection given to its own method",
    Severity.Medium,
    "list.addAll(list), list.removeAll(list) and list.add(list).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2114",
    Group = "Reliability")]
public sealed class CollectionPassedToItselfRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "addAll" or "removeAll" or "containsAll" or "retainAll" or "add" or "putAll" && J.Args(node) is [{ } only] && J.Receiver(node) is { Kind: "identifier" or "field_access" } receiver && J.Same(receiver, only) ? At(node, "The collection is given to itself. Pass the other one.") : null;
}
