using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes without members, parents or annotations.
/// </summary>
[LydiusRule(
    "java/empty-class",
    FindingKind.Sast,
    "Empty class",
    Severity.Low,
    "Classes without members, parents or annotations.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2094",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EmptyClassRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Members(node).Any() && J.Superclass(node) is null && !J.Interfaces(node).Any() && !J.Annotations(node).Any() && !node.Field("body")!.NamedChildren.Any() ? At(node.Field("name")!, "The class holds nothing. Remove it, or make it an interface.") : null;
}
