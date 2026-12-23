using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Controller</c> with <c>@ResponseBody</c> on the class, or on all its routes.
/// </summary>
[LydiusRule(
    "java/rest-controller",
    FindingKind.Sast,
    "@Controller that only returns bodies",
    Severity.Info,
    "@Controller with @ResponseBody on the class, or on all its routes.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6833",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class RestControllerRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Controller") is { } controller && (J.Annotation(node, "ResponseBody") is not null || J.Members(node).Where(m => m.Kind == "method_declaration" && J.Annotations(m).Any(a => J.AnnotationName(a).EndsWith("Mapping", StringComparison.Ordinal))).ToList() is { Count: > 0 } routes && routes.TrueForAll(r => J.Annotation(r, "ResponseBody") is not null)) ? At(controller, "Use @RestController.") : null;
}
