using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>methodMode</c> on a class and <c>classMode</c> on a method do nothing.
/// </summary>
[LydiusRule(
    "java/dirties-context-mode",
    FindingKind.Sast,
    "@DirtiesContext with the mode of something else",
    Severity.Low,
    "methodMode on a class and classMode on a method do nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7177",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class DirtiesContextModeRule() : JavaNodeRule("annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.AnnotationName(node) == "DirtiesContext" && node.Parent?.Parent is { } target && (target.Kind == "class_declaration" ? J.Element(node, "methodMode") is not null : target.Kind == "method_declaration" && J.Element(node, "classMode") is not null))
        {
            return At(node, target.Kind == "class_declaration" ? "methodMode does nothing on a class. Use classMode." : "classMode does nothing on a method. Use methodMode.");
        }

        return null;
    }
}
