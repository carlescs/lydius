using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>return a.x - b.x</c> in <c>compareTo</c> or <c>compare</c>: large numbers overflow and change the sign.
/// </summary>
[LydiusRule(
    "java/subtraction-in-comparator",
    FindingKind.Sast,
    "Comparison by subtraction",
    Severity.Medium,
    "return a.x - b.x in compareTo or compare: large numbers overflow and change the sign.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9354",
    Group = "Reliability")]
public sealed class SubtractionInComparatorRule() : JavaNodeRule("return_statement", "lambda_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (Order(node) is { Kind: "binary_expression" } value && J.Op(value) == "-" && value.Field("left")?.Kind is "field_access" or "method_invocation" or "identifier" && !value.Descendants("method_invocation").Any(c => J.Name(c) is "length" or "size" or "ordinal"))
        {
            return At(value, "Large numbers overflow and change the sign. Use Integer.compare.");
        }

        return null;
    }

    /// <summary>The order that a comparing method returns, or a lambda used as a comparator.</summary>
    private static JavaNode? Order(JavaNode node)
    {
        if (node.Kind == "return_statement")
        {
            return J.Method(node) is { } method && method.Field("name")?.Text is "compareTo" or "compare" && J.Function(node)?.Equals(method) == true ? node.NamedChildren.FirstOrDefault() : null;
        }

        return node.Parent?.Parent is { } user && (J.Name(user) is "sort" or "sorted" or "max" or "min" || J.IsNew(user, "java.util.TreeSet", "java.util.TreeMap", "java.util.PriorityQueue")) && node.Field("parameters")?.NamedChildren.Count() == 2 ? node.Field("body") : null;
    }
}
