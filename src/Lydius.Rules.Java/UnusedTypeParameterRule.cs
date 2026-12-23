using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Type parameters that the method or class never names.
/// </summary>
[LydiusRule(
    "java/unused-type-parameter",
    FindingKind.Sast,
    "Unused type parameter",
    Severity.Low,
    "Type parameters that the method or class never names.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2326",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedTypeParameterRule() : JavaNodeRule("type_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Parent is { } declaration && node.NamedChildren.FirstOrDefault(c => c.Kind == "type_identifier") is { } name && declaration.Descendants("type_identifier").Count(t => t.Text == name.Text) == 1 && J.Annotation(declaration, "Override") is null && !(declaration.Kind == "interface_declaration" || J.Superclass(declaration) is not null) ? At(name, $"Nothing uses {name.Text}. Remove it.") : null;
}
