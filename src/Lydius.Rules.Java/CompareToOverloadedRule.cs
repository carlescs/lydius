using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>compareTo(X)</c> in a class that implements <c>Comparable&lt;Y&gt;</c>.
/// </summary>
[LydiusRule(
    "java/compare-to-overloaded",
    FindingKind.Sast,
    "compareTo for another type",
    Severity.Medium,
    "compareTo(X) in a class that implements Comparable<Y>.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4351",
    Group = "Reliability")]
public sealed class CompareToOverloadedRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "compareTo" } name && J.Parameters(node) is [{ } parameter] && J.Owner(node) is { } type && J.Interfaces(type).FirstOrDefault(i => i.Kind == "generic_type" && node.Tree.IsType(i, "java.lang.Comparable")) is { } comparable && comparable.NamedChildren.Last().NamedChildren.FirstOrDefault() is { } expected && J.Simple(parameter.Field("type")) is { Length: > 0 } actual && actual != J.Simple(expected) && actual != "Object" ? At(name, $"Sorting calls compareTo({J.Simple(expected)}), not this.") : null;
}
