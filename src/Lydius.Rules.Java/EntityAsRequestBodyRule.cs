using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@RequestBody</c>, <c>@ModelAttribute</c> or plain parameters of a class of the same file that is an
/// <c>@Entity</c>: callers can set every column.
/// </summary>
[LydiusRule(
    "java/entity-as-request-body",
    FindingKind.Sast,
    "Entity bound to a request",
    Severity.Medium,
    "@RequestBody, @ModelAttribute or plain parameters of a class of the same file that is an @Entity: callers can set every column.",
    HelpUri = "https://cwe.mitre.org/data/definitions/915.html",
    Group = "Injection")]
public sealed class EntityAsRequestBodyRule() : JavaNodeRule("formal_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Parent is { Kind: "method_declaration" } method && J.Annotations(method).Any(a => J.AnnotationName(a) is "RequestMapping" or "PostMapping" or "PutMapping" or "PatchMapping") && J.Annotation(node, "PathVariable") is null && J.Simple(node.Field("type")) is { Length: > 0 } name && node.Tree.Nodes("class_declaration").Any(c => c.Field("name")?.Text == name && J.Annotation(c, "Entity", "Document") is not null)
            ? At(node, "Callers can set every column of the table (CWE-915). Take a class with only the fields they may change.") : null;
}
