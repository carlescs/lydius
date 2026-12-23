using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Blocks directly in a class: their code belongs in a constructor.
/// </summary>
[LydiusRule(
    "java/instance-initializer",
    FindingKind.Sast,
    "Initializer block that is not static",
    Severity.Low,
    "Blocks directly in a class: their code belongs in a constructor.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1171",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class InstanceInitializerRule() : JavaNodeRule("class_body")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind != "object_creation_expression" && node.NamedChildren.FirstOrDefault(c => c.Kind == "block") is { } block ? At(block, "Readers overlook this. Move it to the constructor.") : null;
}
