using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring can only use one constructor that is required.
/// </summary>
[LydiusRule(
    "java/several-autowired-constructors",
    FindingKind.Sast,
    "@Autowired on several constructors",
    Severity.High,
    "Spring can only use one constructor that is required.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6818",
    Group = "Spring")]
public sealed class SeveralAutowiredConstructorsRule() : JavaNodeRule("constructor_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Autowired") is { } annotation && J.Element(annotation, "required")?.Text != "false" && J.Members(J.Owner(node)).TakeWhile(m => !m.Equals(node)).Any(m => m.Kind == "constructor_declaration" && J.Annotation(m, "Autowired") is { } other && J.Element(other, "required")?.Text != "false") ? At(annotation, "Another constructor has it too, and Spring refuses to choose. Keep one.") : null;
}
