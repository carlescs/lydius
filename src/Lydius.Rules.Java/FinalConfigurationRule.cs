using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring makes a subclass of configuration classes and refuses final ones.
/// </summary>
[LydiusRule(
    "java/final-configuration",
    FindingKind.Sast,
    "final @Configuration class",
    Severity.High,
    "Spring makes a subclass of configuration classes and refuses final ones.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9021",
    Group = "Spring")]
public sealed class FinalConfigurationRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Configuration") is { } annotation && J.Has(node, "final") && J.Element(annotation, "proxyBeanMethods")?.Text != "false" ? At(node.Field("name")!, "Spring makes a subclass of it and refuses to start. Remove final.") : null;
}
