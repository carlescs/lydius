using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Public methods that take or return <c>ArrayList</c>, <c>HashMap</c>, <c>HashSet</c> or <c>LinkedList</c>.
/// </summary>
[LydiusRule(
    "java/concrete-collection-type",
    FindingKind.Sast,
    "Collection class in an API",
    Severity.Low,
    "Public methods that take or return ArrayList, HashMap, HashSet or LinkedList.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1319",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConcreteCollectionTypeRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "public") && J.Annotation(node, "Override") is null && J.Parameters(node).Select(p => p.Field("type")).Prepend(node.Field("type")).FirstOrDefault(t => t is not null && node.Tree.IsAnyType(t, "java.util.ArrayList", "java.util.HashMap", "java.util.HashSet", "java.util.LinkedList", "java.util.TreeMap", "java.util.TreeSet", "java.util.LinkedHashMap")) is { } type ? At(type, "Use the interface: List, Map or Set.") : null;
}
