using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Fields and properties with an initial value that the only constructor sets again.
/// </summary>
[LydiusRule(
    "csharp/overwritten-initializer",
    FindingKind.Sast,
    "Initial value that the constructor replaces",
    Severity.Low,
    "Fields and properties with an initial value that the only constructor sets again.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3604",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class OverwrittenInitializerRule : CSharpNodeRule<SyntaxNode>
{
    protected override RuleMatch? Check(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        var (name, value) = node switch
        {
            PropertyDeclarationSyntax { Initializer: { } initializer } property when !property.Has(SyntaxKind.StaticKeyword) => (property.Identifier.ValueText, initializer),
            VariableDeclaratorSyntax { Initializer: { } initializer, Parent.Parent: FieldDeclarationSyntax field } variable when !field.Has(SyntaxKind.StaticKeyword) && !field.Has(SyntaxKind.ConstKeyword) => (variable.Identifier.ValueText, initializer),
            _ => (string.Empty, null),
        };
        if (value is null || node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { ParameterList: null } type || Facts.IsPartial(type) || type.Members.OfType<ConstructorDeclarationSyntax>().Where(c => !c.Modifiers.Any(SyntaxKind.StaticKeyword)).ToList() is not [{ Body: { } body }])
        {
            return null;
        }

        var before = body.Statements.TakeWhile(s => s is ExpressionStatementSyntax or LocalDeclarationStatementSyntax).ToList();
        var set = before.FindIndex(s => s is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment } && (assignment.Left.ToString() == name && !ConstructorHides(body, name) || assignment.Left.ToString() == "this." + name)
            && !assignment.Right.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText == name && i.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }));
        return set >= 0 && !before.Take(set).Any(s => s.DescendantNodes().Any(d => d is InvocationExpressionSyntax || d is IdentifierNameSyntax i && i.Identifier.ValueText == name)) ? At(value, "The constructor replaces this value. Remove it.") : null;
    }

    private static bool ConstructorHides(BlockSyntax body, string name) => body.Parent is ConstructorDeclarationSyntax constructor && constructor.ParameterList.Parameters.Any(p => p.Identifier.ValueText == name);
}
