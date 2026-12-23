using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>&lt;T&gt;</c> on a method of a class with its own <c>T</c>.
/// </summary>
[LydiusRule(
    "java/type-parameter-shadowed",
    FindingKind.Sast,
    "Type parameter that hides another",
    Severity.Low,
    "<T> on a method of a class with its own T.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4977",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class TypeParameterShadowedRule() : JavaNodeRule("type_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Parent is { Kind: "method_declaration" } method && !J.Has(method, "static") && J.Owner(method)?.Field("type_parameters") is { } outer && node.NamedChildren.FirstOrDefault(c => c.Kind == "type_identifier") is { } name && outer.NamedChildren.Any(p => p.NamedChildren.FirstOrDefault(c => c.Kind == "type_identifier")?.Text == name.Text) ? At(name, $"This is another {name.Text} than that of the class. Rename it.") : null;
}
