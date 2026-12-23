using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Function&lt;A, Boolean&gt;</c>, <c>Supplier&lt;Integer&gt;</c> and <c>BinaryOperator&lt;Integer&gt;</c>, where
/// <c>Predicate</c>, <c>IntSupplier</c> and <c>IntBinaryOperator</c> make no objects.
/// </summary>
[LydiusRule(
    "java/boxed-functional-interface",
    FindingKind.Sast,
    "Functional interface that boxes numbers",
    Severity.Info,
    "Function<A, Boolean>, Supplier<Integer> and BinaryOperator<Integer>, where Predicate, IntSupplier and IntBinaryOperator make no objects.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4276",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class BoxedFunctionalInterfaceRule() : JavaNodeRule("generic_type")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind is "formal_parameter" or "local_variable_declaration" or "field_declaration" && Better(node) is { } better ? At(node, $"Use {better}, which makes no objects.") : null;

    private static string? Better(JavaNode type)
    {
        var arguments = type.NamedChildren.FirstOrDefault(c => c.Kind == "type_arguments")?.NamedChildren.Select(a => a.Text).ToList() ?? [];
        static string? Number(string name) => name switch { "Integer" => "Int", "Long" => "Long", "Double" => "Double", _ => null };
        return (J.Simple(type), arguments) switch
        {
            ("Function", [_, "Boolean"]) => "Predicate",
            ("Function", [var from, var to]) when Number(from) is { } first && Number(to) is { } second => first == second ? $"{first}UnaryOperator" : $"{first}To{second}Function",
            ("Function", [_, var to]) when Number(to) is { } number => $"To{number}Function",
            ("Function", [var from, _]) when Number(from) is { } number => $"{number}Function",
            ("BiFunction", [_, _, "Boolean"]) => "BiPredicate",
            ("Supplier", ["Boolean"]) => "BooleanSupplier",
            ("Supplier", [var only]) when Number(only) is { } number => $"{number}Supplier",
            ("Consumer", [var only]) when Number(only) is { } number => $"{number}Consumer",
            ("Predicate", [var only]) when Number(only) is { } number => $"{number}Predicate",
            ("UnaryOperator", [var only]) when Number(only) is { } number => $"{number}UnaryOperator",
            ("BinaryOperator", [var only]) when Number(only) is { } number => $"{number}BinaryOperator",
            _ => null,
        };
    }
}
