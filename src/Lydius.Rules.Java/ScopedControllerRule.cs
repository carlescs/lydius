using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Controller</c> classes with <c>@Scope</c> other than singleton: a sign that they keep state.
/// </summary>
[LydiusRule(
    "java/scoped-controller",
    FindingKind.Sast,
    "@Scope on a controller",
    Severity.Medium,
    "@Controller classes with @Scope other than singleton: a sign that they keep state.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3750",
    Group = "Spring")]
public sealed class ScopedControllerRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Controller", "RestController") is not null && J.Annotation(node, "Scope") is { } scope && J.Text(J.Element(scope, "value")) != "singleton" ? At(scope, "Controllers should keep no state. Remove the scope, and use method parameters or the session.") : null;
}
