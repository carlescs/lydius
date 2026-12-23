using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods that return <c>Optional</c> with <c>return null</c>, and comparisons of an <c>Optional</c> with
/// <c>null</c>.
/// </summary>
[LydiusRule(
    "java/optional-null",
    FindingKind.Sast,
    "null in place of an Optional",
    Severity.High,
    "Methods that return Optional with return null, and comparisons of an Optional with null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2789",
    Group = "Reliability")]
public sealed class OptionalNullRule() : JavaNodeRule("return_statement", "binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "return_statement")
        {
            return J.IsNull(node.NamedChildren.FirstOrDefault()) && J.Function(node) is { Kind: "method_declaration" } method && node.Tree.IsType(method.Field("type"), "java.util.Optional") ? At(node, "Callers trust that this is never null. Return Optional.empty().") : null;
        }

        return J.Op(node) is "==" or "!=" && J.IsNull(node.Field("right")) && J.Is(node.Field("left"), "java.util.Optional") ? At(node, "An Optional should never be null. Use isPresent() or isEmpty().") : null;
    }
}
