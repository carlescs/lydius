using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Parameters and caught exceptions given a new value before anything read the one that was passed.
/// </summary>
[LydiusRule(
    "csharp/parameter-overwritten",
    FindingKind.Sast,
    "Parameter overwritten before it is read",
    Severity.Low,
    "Parameters and caught exceptions given a new value before anything read the one that was passed.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1226",
    Group = "Reliability")]
public sealed class ParameterOverwrittenRule : CSharpNodeRule<AssignmentExpressionSyntax>
{
    protected override RuleMatch? Check(AssignmentExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!node.IsKind(SyntaxKind.SimpleAssignmentExpression) || node.Left is not IdentifierNameSyntax target
            || node.Parent is not ExpressionStatementSyntax { Parent: BlockSyntax block } statement
            || block.Parent is not (BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or CatchClauseSyntax))
        {
            return null;
        }

        var name = target.Identifier.ValueText;
        var isTarget = block.Parent switch
        {
            BaseMethodDeclarationSyntax method => method.ParameterList.Parameters.Any(p => p.Identifier.ValueText == name && !p.Modifiers.Any(m => m.Kind() is SyntaxKind.OutKeyword or SyntaxKind.RefKeyword)),
            LocalFunctionStatementSyntax local => local.ParameterList.Parameters.Any(p => p.Identifier.ValueText == name && p.Modifiers.Count == 0),
            CatchClauseSyntax clause => clause.Declaration?.Identifier.ValueText == name,
            _ => false,
        };
        var isRead = block.Statements.TakeWhile(s => s != statement).Any(s => s.DescendantTokens().Any(t => t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == name))
            || node.Right.DescendantTokens().Any(t => t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == name)
            || (block.Parent as ConstructorDeclarationSyntax)?.Initializer?.DescendantTokens().Any(t => t.ValueText == name) == true
            || (block.Parent as CatchClauseSyntax)?.Filter is not null;
        return isTarget && !isRead ? At(node, $"{name} is overwritten before its value is read, so what the caller passed is ignored. Use a new local variable.") : null;
    }
}
