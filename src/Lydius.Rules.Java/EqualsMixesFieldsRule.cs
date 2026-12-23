using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a == other.b</c> in <c>equals</c>, next to a field <c>a</c> in both.
/// </summary>
[LydiusRule(
    "java/equals-mixes-fields",
    FindingKind.Sast,
    "equals that compares two different fields",
    Severity.High,
    "a == other.b in equals, next to a field a in both.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9350",
    Group = "Reliability")]
public sealed class EqualsMixesFieldsRule() : JavaNodeRule("binary_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Method(node) is not { } method || method.Field("name")?.Text != "equals" || J.Parameters(method).Count != 1)
        {
            return null;
        }

        var (mine, other) = Compared(node);
        var fields = J.Members(J.Owner(method)).Where(m => m.Kind == "field_declaration" && !J.Has(m, "static")).Select(m => m.Field("declarator")?.Field("name")?.Text).ToHashSet(StringComparer.Ordinal);
        return Own(mine) is { } first && other is { Kind: "field_access" } && other.Field("object")?.Kind == "identifier" && other.Field("field")?.Text is { } second && first != second && fields.Contains(first) && fields.Contains(second)
            ? At(node, $"This compares {first} with {second}. Compare each with its own.") : null;
    }

    private static string? Own(JavaNode? node) => node switch
    {
        { Kind: "identifier" } => node.Text,
        { Kind: "field_access" } when node.Field("object")?.Kind == "this" => node.Field("field")?.Text,
        _ => null,
    };

    private static (JavaNode? First, JavaNode? Second) Compared(JavaNode node)
    {
        if (node.Kind == "binary_expression")
        {
            return J.Op(node) is "==" or "!=" ? (node.Field("left"), node.Field("right")) : (null, null);
        }

        if (J.IsStaticCall(node, "java.util.Objects", "equals") || J.IsStaticCall(node, "java.lang.Double", "compare"))
        {
            return (J.Arg(node, 0), J.Arg(node, 1));
        }

        return J.Name(node) is "equals" or "equalsIgnoreCase" && J.Args(node).Count == 1 ? (J.Receiver(node), J.Arg(node, 0)) : (null, null);
    }
}
