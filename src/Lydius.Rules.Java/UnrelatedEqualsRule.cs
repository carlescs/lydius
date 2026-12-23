using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.equals(number)</c>, an array with something else, or anything with <c>null</c>.
/// </summary>
[LydiusRule(
    "java/unrelated-equals",
    FindingKind.Sast,
    "equals between types that are never equal",
    Severity.Medium,
    "text.equals(number), an array with something else, or anything with null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2159",
    Group = "Reliability")]
public sealed class UnrelatedEqualsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) == "equals" && J.Args(node) is [{ } other] && J.Receiver(node) is { } receiver && !J.IsInTest(node))
        {
            if (J.IsNull(other))
            {
                return At(node, "An object never equals null. Use == null.");
            }

            return Kind(receiver) is { } first && Kind(other) is { } second && first != second ? At(node, $"A {first} never equals a {second}.") : null;
        }

        return null;
    }

    private static string? Kind(JavaNode node)
    {
        if (J.IsArray(node))
        {
            return "array";
        }

        if (J.IsString(node))
        {
            return "String";
        }

        if (J.IsBoxed(node))
        {
            return J.Simple(J.TypeOf(node));
        }

        if (J.IsList(node))
        {
            return "List";
        }

        if (J.IsMap(node))
        {
            return "Map";
        }

        if (J.Is(node, "java.lang.StringBuilder"))
        {
            return "StringBuilder";
        }

        if (J.Is(node, "java.math.BigDecimal"))
        {
            return "BigDecimal";
        }

        return J.Primitive(node) is { } primitive && J.IsLiteral(J.Inner(node)) ? primitive switch { "int" => "Integer", "long" => "Long", "double" => "Double", "char" => "Character", "boolean" => "Boolean", _ => null } : null;
    }
}
