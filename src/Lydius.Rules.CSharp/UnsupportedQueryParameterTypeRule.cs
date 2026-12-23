using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Blazor <c>[SupplyParameterFromQuery]</c> properties of a type the router cannot parse from a query string:
/// rendering throws.
/// </summary>
[LydiusRule(
    "csharp/unsupported-query-parameter-type",
    FindingKind.Sast,
    "Unsupported query parameter type",
    Severity.Medium,
    "Blazor [SupplyParameterFromQuery] properties of a type the router cannot parse from a query string: rendering throws.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6797",
    Group = "Reliability")]
public sealed class UnsupportedQueryParameterTypeRule : CSharpNodeRule<PropertyDeclarationSyntax>
{
    protected override RuleMatch? Check(PropertyDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.HasAttribute(node.AttributeLists, "SupplyParameterFromQuery") && !Supported.Contains(ElementName(node.Type)) && ElementName(node.Type).Length > 0
            ? At(node, node.Identifier, $"Blazor cannot read a {node.Type} from the query string. Use a string, number, bool, date or Guid, or an array of them.")
            : null;

    private static readonly HashSet<string> Supported = new(StringComparer.Ordinal)
    {
        "bool", "string", "decimal", "double", "float", "int", "long", "Boolean", "String", "Decimal", "Double", "Single", "Int32", "Int64",
        "DateTime", "DateOnly", "TimeOnly", "Guid",
    };

    private static string ElementName(TypeSyntax type) => type switch
    {
        NullableTypeSyntax nullable => ElementName(nullable.ElementType),
        ArrayTypeSyntax array => ElementName(array.ElementType),
        PredefinedTypeSyntax predefined => predefined.Keyword.ValueText,
        _ => Expressions.NameOf(type) ?? string.Empty,
    };
}
