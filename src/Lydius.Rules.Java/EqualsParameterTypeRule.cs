using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>equals(Type other)</c> overloads <c>equals</c> instead of overriding it: collections call the other one.
/// </summary>
[LydiusRule(
    "java/equals-parameter-type",
    FindingKind.Sast,
    "equals that does not take an Object",
    Severity.Medium,
    "equals(Type other) overloads equals instead of overriding it: collections call the other one.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1201",
    Group = "Reliability")]
public sealed class EqualsParameterTypeRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "equals" } name && J.Parameters(node) is [{ } parameter] && node.Field("type")?.Kind == "boolean_type" && !J.Has(node, "static") && J.Simple(parameter.Field("type")) != "Object" && J.Owner(node) is { } type && !J.Members(type).Any(m => m.Kind == "method_declaration" && m.Field("name")?.Text == "equals" && J.Parameters(m) is [{ } p] && J.Simple(p.Field("type")) == "Object")
            ? At(name, "Collections call equals(Object), which this does not override.") : null;
}
