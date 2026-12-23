using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new HashMap&lt;&gt;(list.size())</c> grows before all are in: it is full at three quarters.
/// <c>HashMap.newHashMap(n)</c> (Java 19) is not.
/// </summary>
[LydiusRule(
    "java/collection-sized-by-elements",
    FindingKind.Sast,
    "Map too small for what goes in",
    Severity.Info,
    "new HashMap<>(list.size()) grows before all are in: it is full at three quarters. HashMap.newHashMap(n) (Java 19) is not.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6485",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CollectionSizedByElementsRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "java.util.HashMap", "java.util.HashSet", "java.util.LinkedHashMap", "java.util.LinkedHashSet") && J.Args(node) is [{ Kind: "method_invocation" } size] && J.Name(size) == "size" ? At(node, "It grows before all are in. Use HashMap.newHashMap(n) or HashSet.newHashSet(n).") : null;
}
