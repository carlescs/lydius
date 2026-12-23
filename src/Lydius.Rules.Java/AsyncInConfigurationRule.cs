using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring does not support <c>@Async</c> methods in configuration classes.
/// </summary>
[LydiusRule(
    "java/async-in-configuration",
    FindingKind.Sast,
    "@Async in a @Configuration class",
    Severity.Medium,
    "Spring does not support @Async methods in configuration classes.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6817",
    Group = "Spring")]
public sealed class AsyncInConfigurationRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Async") is { } annotation && J.Annotation(J.Owner(node), "Configuration") is not null ? At(annotation, "Spring does not support this here. Move the method to a component.") : null;
}
