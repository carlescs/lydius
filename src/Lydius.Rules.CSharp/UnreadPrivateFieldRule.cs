using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private fields that are only assigned: their value is never used.
/// </summary>
[LydiusRule(
    "csharp/unread-private-field",
    FindingKind.Sast,
    "Private field written but never read",
    Severity.Low,
    "Private fields that are only assigned: their value is never used.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4487",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnreadPrivateFieldRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!Facts.IsPrivate(node) || node.AttributeLists.Count > 0 || node.Parent is not TypeDeclarationSyntax type || Facts.IsPartial(type) || type.AttributeLists.Count > 0
            || node.Declaration.Variables is not [var variable] || model.GetTypeInfo(node.Declaration.Type, ct).Type is not { TypeKind: not TypeKind.Error } fieldType
            || Facts.IsOrDerives(fieldType, "System.IDisposable"))
        {
            return null;
        }

        var name = variable.Identifier.ValueText;
        var uses = type.DescendantNodes().OfType<IdentifierNameSyntax>().Where(i => i.Identifier.ValueText == name && model.GetSymbolInfo(i, ct).Symbol is IFieldSymbol or null).ToList();
        return uses.Count > 0 && uses.All(IsOnlyAssigned)
            ? At(node, variable.Identifier, $"{name} is assigned but never read. Remove it, or use its value.")
            : null;
    }

    private static bool IsOnlyAssigned(IdentifierNameSyntax use)
    {
        SyntaxNode target = use.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } self ? self : use;
        return target.Parent is AssignmentExpressionSyntax { Parent: ExpressionStatementSyntax or ArrowExpressionClauseSyntax } assignment && assignment.Left == target && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression);
    }
}
