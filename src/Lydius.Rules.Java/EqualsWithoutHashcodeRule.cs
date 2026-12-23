using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes that override only one of the two: equal objects land in different places of a <c>HashMap</c>.
/// </summary>
[LydiusRule(
    "java/equals-without-hashcode",
    FindingKind.Sast,
    "equals or hashCode without the other",
    Severity.Medium,
    "Classes that override only one of the two: equal objects land in different places of a HashMap.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1206",
    Group = "Reliability")]
public sealed class EqualsWithoutHashcodeRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("name") is { } name && (name.Text == "equals" && J.Parameters(node) is [{ } parameter] && J.Simple(parameter.Field("type")) == "Object" || name.Text == "hashCode" && J.Parameters(node).Count == 0) && !J.Has(node, "abstract") && !J.Has(node, "static") && J.Owner(node) is { Kind: "class_declaration" or "enum_declaration" or "record_declaration" } type && J.MethodNamed(type, name.Text == "equals" ? "hashCode" : "equals", name.Text == "equals" ? 0 : 1) is null
            && (J.Superclass(type) is null || name.Text == "equals"))
        {
            return At(name, $"Hash maps and sets need both. Override {(name.Text == "equals" ? "hashCode" : "equals")} as well.");
        }

        return null;
    }
}
