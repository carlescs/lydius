using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>public</c> and <c>abstract</c> in interfaces, <c>static</c> on nested enums, records and interfaces, and
/// <c>final</c> on methods of final classes.
/// </summary>
[LydiusRule(
    "java/redundant-modifier",
    FindingKind.Sast,
    "Superfluous modifier",
    Severity.Info,
    "public and abstract in interfaces, static on nested enums, records and interfaces, and final on methods of final classes.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2333",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantModifierRule() : JavaNodeRule("method_declaration", "constant_declaration", "enum_declaration", "interface_declaration", "record_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "interface_body" && (J.Has(node, "public") || node.Kind == "method_declaration" && J.Has(node, "abstract")) || node.Kind is "enum_declaration" or "interface_declaration" or "record_declaration" && node.Parent?.Kind is "class_body" or "interface_body" && J.Has(node, "static") || node.Kind == "method_declaration" && J.Has(node, "final") && J.Owner(node) is { Kind: "class_declaration" } type && J.Has(type, "final") && !J.Annotations(node).Any() ? At(J.Modifiers(node)!, "Java already implies this. Remove it.") : null;
}
