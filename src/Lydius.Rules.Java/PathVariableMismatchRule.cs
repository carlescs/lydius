using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@PathVariable String id</c> where neither the method's nor the class's route has <c>{id}</c>.
/// </summary>
[LydiusRule(
    "java/path-variable-mismatch",
    FindingKind.Sast,
    "@PathVariable that the route does not have",
    Severity.High,
    "@PathVariable String id where neither the method's nor the class's route has {id}.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6856",
    Group = "Spring")]
public sealed class PathVariableMismatchRule() : JavaNodeRule("formal_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Annotation(node, "PathVariable") is not { } annotation || node.Parent?.Parent is not { Kind: "method_declaration" } method || J.Element(annotation, "required")?.Text == "false" || J.Simple(node.Field("type")) == "Map")
        {
            return null;
        }

        var routes = J.Annotations(method).Concat(J.Owner(method) is { } type ? J.Annotations(type) : []).Where(a => J.AnnotationName(a).EndsWith("Mapping", StringComparison.Ordinal)).ToList();
        var name = J.Text(J.Element(annotation, "value") ?? J.Element(annotation, "name")) ?? (J.Element(annotation, "value") is null && J.Element(annotation, "name") is null ? J.ParameterName(node) : null);
        var isKnown = routes.TrueForAll(r => !r.Descendants("identifier").Any(i => i.Parent?.Kind is "annotation_argument_list" or "element_value_array_initializer" or "binary_expression" || i.Parent?.Kind == "element_value_pair" && i.Equals(i.Parent.Field("value"))) && !r.Descendants("field_access").Any(f => f.Text.Contains("PATH", StringComparison.OrdinalIgnoreCase) || f.Text.Contains("URL", StringComparison.OrdinalIgnoreCase)));
        var hasRoute = routes.Exists(r => J.AnnotationName(r) != "RequestMapping" || r.Parent?.Parent?.Kind == "method_declaration");
        return name is not null && hasRoute && isKnown && J.Superclass(J.Owner(method)) is null && !routes.Exists(r => r.Text.Contains($"{{{name}}}", StringComparison.Ordinal) || r.Text.Contains($"{{{name}:", StringComparison.Ordinal) || r.Text.Contains($"{{*{name}}}", StringComparison.Ordinal))
            ? At(node, $"The route has no {{{name}}}, so every request fails.") : null;
    }
}
