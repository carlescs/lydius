using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>long a = x * 1000</c> with <c>int</c> numbers may overflow first, and <c>double b = x / 2</c> drops the
/// fraction.
/// </summary>
[LydiusRule(
    "java/cast-after-operation",
    FindingKind.Sast,
    "Whole-number calculation given to a wider type",
    Severity.Medium,
    "long a = x * 1000 with int numbers may overflow first, and double b = x / 2 drops the fraction.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2184",
    Group = "Reliability")]
public sealed class CastAfterOperationRule() : JavaNodeRule("variable_declarator", "return_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        var target = Target(node);
        var value = node.Kind == "variable_declarator" ? node.Field("value") : node.NamedChildren.FirstOrDefault();
        if (target is not ("long" or "double" or "float") || value is null || J.Inner(value) is not { Kind: "binary_expression" } calculation || J.Primitive(calculation) != "int")
        {
            return null;
        }

        var isConstant = calculation.Descendants("identifier").All(i => J.VariableOf(i) is { } v && J.Has(v.Declaration, "final") && J.IsNumber(v.Value));
        if (J.Op(calculation) == "/" && target != "long" && !(J.Integer(calculation.Field("left")) is { } first && J.Integer(calculation.Field("right")) is > 0 and var second && first % second == 0))
        {
            return At(calculation, "Both numbers are whole, so the fraction is lost before it is stored. Cast one to double.");
        }

        return J.Op(calculation) == "*" && target == "long" && !isConstant ? At(calculation, "This overflows as an int before it is stored. Write one of the numbers as long: 1000L.") : null;
    }

    /// <summary>The type the value is stored in or returned as.</summary>
    private static string? Target(JavaNode node)
    {
        if (node.Kind == "variable_declarator")
        {
            return node.Parent?.Field("type")?.Text;
        }

        return J.Function(node) is { Kind: "method_declaration" } method ? method.Field("type")?.Text : null;
    }
}
