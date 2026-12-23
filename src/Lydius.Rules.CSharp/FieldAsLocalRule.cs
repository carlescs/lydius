using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private fields that one method uses, and always sets before it reads them.
/// </summary>
[LydiusRule(
    "csharp/field-as-local",
    FindingKind.Sast,
    "Private field used as a local variable",
    Severity.Low,
    "Private fields that one method uses, and always sets before it reads them.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1450",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FieldAsLocalRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!Facts.IsPrivate(node) || node.Has(SyntaxKind.ReadOnlyKeyword) || node.Has(SyntaxKind.ConstKeyword) || node.Has(SyntaxKind.StaticKeyword) || node.AttributeLists.Count > 0 || node.Parent is not TypeDeclarationSyntax type || Facts.IsPartial(type) || node.Declaration.Variables is not [{ Initializer: null } variable])
        {
            return null;
        }

        var name = variable.Identifier.ValueText;
        var uses = type.DescendantNodes().OfType<IdentifierNameSyntax>().Where(i => i.Identifier.ValueText == name).ToList();
        if (uses.Count < 2 || uses[0].FirstAncestorOrSelf<MethodDeclarationSyntax>() is not { Body: { } body } method || method.Parent != type || uses.Exists(u => u.FirstAncestorOrSelf<MethodDeclarationSyntax>() != method || Expressions.IsInNestedFunction(u, body)))
        {
            return null;
        }

        return uses[0].Parent is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Parent: ExpressionStatementSyntax statement } assignment && assignment.Left == uses[0] && statement.Parent == body
            && !assignment.Right.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText == name) ? At(node, variable.Identifier, $"Only {method.Identifier.ValueText} uses {name}, and it sets it first. Make it a local variable.") : null;
    }
}
