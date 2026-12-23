using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>getAnnotation(Override.class)</c>, <c>SuppressWarnings</c> and annotations of the file without <c>RUNTIME</c>
/// retention: always <c>null</c>.
/// </summary>
[LydiusRule(
    "java/reflection-of-source-annotation",
    FindingKind.Sast,
    "Reflection on an annotation that is gone at run time",
    Severity.Medium,
    "getAnnotation(Override.class), SuppressWarnings and annotations of the file without RUNTIME retention: always null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2109",
    Group = "Reliability")]
public sealed class ReflectionOfSourceAnnotationRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "getAnnotation" or "isAnnotationPresent" or "getDeclaredAnnotation" or "getAnnotationsByType" && J.Args(node) is [{ Kind: "class_literal" } type] && type.NamedChildren.FirstOrDefault()?.Text is { } name && (name is "Override" or "SuppressWarnings" || node.Tree.Nodes("annotation_type_declaration").FirstOrDefault(a => a.Field("name")?.Text == name) is { } declared && !(J.Annotation(declared, "Retention")?.Text.Contains("RUNTIME", StringComparison.Ordinal) ?? false)) ? At(node, $"@{name} is not kept at run time, so this finds nothing.") : null;
}
