using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Iterator</c> does the same, with shorter names and a place in every loop.
/// </summary>
[LydiusRule(
    "java/enumeration-implemented",
    FindingKind.Sast,
    "Class that implements Enumeration",
    Severity.Info,
    "Iterator does the same, with shorter names and a place in every loop.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1150",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class EnumerationImplementedRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Implements(node, "java.util.Enumeration") ? At(node.Field("name")!, "Implement Iterator.") : null;
}
