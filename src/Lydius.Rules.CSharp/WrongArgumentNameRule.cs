using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ArgumentException</c>, <c>ArgumentNullException</c> and <c>ArgumentOutOfRangeException</c> created with a
/// parameter name the method does not have, or with the message where the name goes.
/// </summary>
[LydiusRule(
    "csharp/wrong-argument-name",
    FindingKind.Sast,
    "Exception names a parameter that does not exist",
    Severity.Medium,
    "ArgumentException, ArgumentNullException and ArgumentOutOfRangeException created with a parameter name the method does not have, or with the message where the name goes.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3928",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class WrongArgumentNameRule : CSharpNodeRule<ObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(ObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        var name = Expressions.NameOf(node.Type);
        var index = name switch { "ArgumentNullException" or "ArgumentOutOfRangeException" => 0, "ArgumentException" => 1, _ => -1 };
        if (index < 0 || node.ArgumentList?.Arguments.ElementAtOrDefault(index)?.Expression is not LiteralExpressionSyntax { RawKind: (int)SyntaxKind.StringLiteralExpression } literal || node.ArgumentList.Arguments.Any(a => a.NameColon is not null))
        {
            return null;
        }

        var names = node.Ancestors().SelectMany(Parameters).ToHashSet(StringComparer.Ordinal);
        return names.Count > 0 && !names.Contains(literal.Token.ValueText.Split('.')[0])
            ? At(literal, $"The method has no parameter \"{literal.Token.ValueText}\". Name the one that is wrong, with nameof.")
            : null;
    }

    private static IEnumerable<string> Parameters(SyntaxNode node) => node switch
    {
        BaseMethodDeclarationSyntax method => method.ParameterList.Parameters.Select(p => p.Identifier.ValueText),
        LocalFunctionStatementSyntax local => local.ParameterList.Parameters.Select(p => p.Identifier.ValueText),
        ParenthesizedLambdaExpressionSyntax lambda => lambda.ParameterList.Parameters.Select(p => p.Identifier.ValueText),
        SimpleLambdaExpressionSyntax lambda => [lambda.Parameter.Identifier.ValueText],
        IndexerDeclarationSyntax indexer => indexer.ParameterList.Parameters.Select(p => p.Identifier.ValueText).Append("value"),
        AccessorDeclarationSyntax => ["value"],
        TypeDeclarationSyntax { ParameterList: { } primary } => primary.Parameters.Select(p => p.Identifier.ValueText),
        _ => [],
    };
}
