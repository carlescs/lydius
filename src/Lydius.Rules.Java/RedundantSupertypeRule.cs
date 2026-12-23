using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>extends Object</c>, and <c>Collection</c> or <c>Iterable</c> next to <c>List</c> or <c>Set</c>.
/// </summary>
[LydiusRule(
    "java/redundant-supertype",
    FindingKind.Sast,
    "Superfluous parent",
    Severity.Info,
    "extends Object, and Collection or Iterable next to List or Set.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1939",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantSupertypeRule() : JavaNodeRule("class_declaration", "interface_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Superclass(node) is { } parent && node.Tree.IsType(parent, "java.lang.Object"))
        {
            return At(parent, "Every class does. Remove it.");
        }

        return J.Interfaces(node).ToList() is { Count: > 1 } interfaces && interfaces.Find(i => J.Simple(i) is "Collection" or "Iterable") is { } extra && interfaces.Exists(i => node.Tree.IsAnyType(i, "java.util.List", "java.util.Set", "java.util.Queue", "java.util.Deque")) ? At(extra, "Another interface in the list extends this one. Remove it.") : null;
    }
}
