using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods that return a collection or an array with <c>return null</c>.
/// </summary>
[LydiusRule(
    "java/null-collection-returned",
    FindingKind.Sast,
    "null returned instead of an empty collection",
    Severity.Low,
    "Methods that return a collection or an array with return null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1168",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NullCollectionReturnedRule() : JavaNodeRule("return_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNull(node.NamedChildren.FirstOrDefault()) && J.Function(node) is { Kind: "method_declaration" } method && method.Field("type") is { } type && (type.Kind == "array_type" || node.Tree.IsAnyType(type, "java.util.List", "java.util.Set", "java.util.Collection", "java.util.Map", "java.util.stream.Stream", "java.lang.Iterable")) && J.Annotation(method, "Nullable", "CheckForNull") is null ? At(node, "Every caller has to test for this. Return an empty one.") : null;
}
