using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Properties that return <c>ToArray()</c>, <c>ToList()</c> or <c>Clone()</c> of a field: readers do not expect each
/// read to copy.
/// </summary>
[LydiusRule(
    "csharp/collection-copied-by-property",
    FindingKind.Sast,
    "Property that copies a collection",
    Severity.Low,
    "Properties that return ToArray(), ToList() or Clone() of a field: readers do not expect each read to copy.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2365",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class CollectionCopiedByPropertyRule : CSharpNodeRule<PropertyDeclarationSyntax>
{
    protected override RuleMatch? Check(PropertyDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        (node.ExpressionBody?.Expression ?? node.AccessorList?.Accessors.FirstOrDefault(a => a.IsKind(SyntaxKind.GetAccessorDeclaration)) switch
            {
                { ExpressionBody.Expression: { } arrow } => arrow,
                { Body.Statements: [ReturnStatementSyntax { Expression: { } returned }] } => returned,
                _ => null,
            }) is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } copy && Facts.CalledName(copy) is "ToArray" or "ToList" or "Clone"
                && Facts.Receiver(copy) is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }
                ? At(node, node.Identifier, $"Every read of {node.Identifier.ValueText} copies the whole collection. Return a read-only view, or make it a method.")
                : null;
}
