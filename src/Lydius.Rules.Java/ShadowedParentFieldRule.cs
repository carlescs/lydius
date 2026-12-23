using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Fields with the name of a (not private) field of a parent, or of the class around it, in the same file.
/// </summary>
[LydiusRule(
    "java/shadowed-parent-field",
    FindingKind.Sast,
    "Field that hides one of the parent",
    Severity.Low,
    "Fields with the name of a (not private) field of a parent, or of the class around it, in the same file.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2387",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ShadowedParentFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "static") && node.Field("declarator")?.Field("name") is { } name && J.Owner(node) is { Kind: "class_declaration" } type && J.Simple(J.Superclass(type)) is { Length: > 0 } parent && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == parent) is { } declared && J.Members(declared).Any(m => m.Kind == "field_declaration" && !J.Has(m, "private") && m.Fields("declarator").Any(d => d.Field("name")?.Text == name.Text)) ? At(name, $"{parent} has a field with this name too. Rename this one, or use the other.") : null;
}
