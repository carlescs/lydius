using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>class Date extends java.util.Date</c>.
/// </summary>
[LydiusRule(
    "java/name-of-parent",
    FindingKind.Sast,
    "Class with the name of its parent",
    Severity.Low,
    "class Date extends java.util.Date.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2176",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class NameOfParentRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && (J.Simple(J.Superclass(node)) == name.Text || J.Interfaces(node).Any(i => J.Simple(i) == name.Text)) ? At(name, "Two types with one name are easily confused. Rename this one.") : null;
}
