using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@RequestParam(required = false) int page</c>: a request without it fails.
/// </summary>
[LydiusRule(
    "java/optional-primitive-parameter",
    FindingKind.Sast,
    "Optional request parameter with a primitive type",
    Severity.Medium,
    "@RequestParam(required = false) int page: a request without it fails.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6814",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class OptionalPrimitiveParameterRule() : JavaNodeRule("formal_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Kind is "integral_type" or "boolean_type" or "floating_point_type" && J.Annotation(node, "RequestParam", "PathVariable", "RequestHeader") is { } annotation && J.Element(annotation, "required")?.Text == "false" && J.Element(annotation, "defaultValue") is null ? At(node, "Without the parameter, Spring cannot put null in here and answers with an error. Use Integer…, or a defaultValue.") : null;
}
