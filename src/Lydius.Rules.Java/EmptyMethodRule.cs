using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods and blocks without code or a comment that says why (constructors, and methods of abstract classes and
/// adapters, are left out).
/// </summary>
[LydiusRule(
    "java/empty-method",
    FindingKind.Sast,
    "Empty method or block",
    Severity.Low,
    "Methods and blocks without code or a comment that says why (constructors, and methods of abstract classes and adapters, are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1186",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyMethodRule() : JavaNodeRule("method_declaration", "if_statement", "for_statement", "enhanced_for_statement", "synchronized_statement", "finally_clause")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "method_declaration")
        {
            return node.Field("body") is { } body && IsEmpty(body) && !J.Annotations(node).Any(a => J.AnnotationName(a) is not "Override") && J.Owner(node) is { Kind: "class_declaration" } type && !J.Has(type, "abstract") && J.Annotation(node, "Override") is null && !J.Has(node, "protected") ? At(node.Field("name")!, "Say in a comment why this does nothing, or remove it.") : null;
        }

        return (node.Field("body") ?? node.Field("consequence") ?? node.NamedChildren.LastOrDefault(c => c.Kind == "block")) is { } block && IsEmpty(block) && !(node.Kind == "for_statement" && node.Field("update") is not null) ? At(block, "Say in a comment why this is empty, or remove it.") : null;
    }

    private static bool IsEmpty(JavaNode node) => node.Kind == "block" && !node.NamedChildren.Any();
}
