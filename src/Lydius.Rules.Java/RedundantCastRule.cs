using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(String) text</c> where the variable is declared as a <c>String</c>.
/// </summary>
[LydiusRule(
    "java/redundant-cast",
    FindingKind.Sast,
    "Cast to the type it already has",
    Severity.Info,
    "(String) text where the variable is declared as a String.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1905",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantCastRule() : JavaNodeRule("cast_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("value") is { Kind: "identifier" } value && J.TypeOf(value) is { } type && type.Kind is not ("variable_declarator" or "spread_parameter") && J.Same(type, node.Field("type")) && type.Kind != "generic_type" ? At(node, "It has this type already. Remove the cast.") : null;
}
