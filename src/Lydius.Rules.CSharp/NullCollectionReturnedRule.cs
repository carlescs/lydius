using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods and properties that return <c>null</c> where their type is an array or a collection: every caller must
/// check before iterating.
/// </summary>
[LydiusRule(
    "csharp/null-collection-returned",
    FindingKind.Sast,
    "null returned for a collection",
    Severity.Low,
    "Methods and properties that return null where their type is an array or a collection: every caller must check before iterating.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1168",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NullCollectionReturnedRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!node.IsKind(SyntaxKind.NullLiteralExpression) || node.Parent is not (ReturnStatementSyntax or ArrowExpressionClauseSyntax)
            || node.Ancestors().First(a => a is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or MemberDeclarationSyntax) is not (MethodDeclarationSyntax or PropertyDeclarationSyntax))
        {
            return null;
        }

        var type = node.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault() switch
        {
            MethodDeclarationSyntax method => method.ReturnType,
            PropertyDeclarationSyntax property => property.Type,
            _ => null,
        };
        return type is not (null or NullableTypeSyntax) && model.GetTypeInfo(type, ct).Type is { } symbol && symbol.SpecialType != SpecialType.System_String
            && (symbol.TypeKind == TypeKind.Array || symbol.TypeKind != TypeKind.Error && symbol.Name is not "IAsyncEnumerable" && symbol.ContainingNamespace?.ToDisplayString().StartsWith("System.Collections", StringComparison.Ordinal) == true)
            ? At(node, "Return an empty collection, so callers can iterate over it without a check.")
            : null;
    }
}
