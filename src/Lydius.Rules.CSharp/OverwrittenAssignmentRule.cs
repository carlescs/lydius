using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Locals assigned in one statement and again in the next, which does not read them: the first value is lost.
/// </summary>
[LydiusRule(
    "csharp/overwritten-assignment",
    FindingKind.Sast,
    "Value overwritten before it is read",
    Severity.Low,
    "Locals assigned in one statement and again in the next, which does not read them: the first value is lost.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1854",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class OverwrittenAssignmentRule : CSharpNodeRule<AssignmentExpressionSyntax>
{
    protected override RuleMatch? Check(AssignmentExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!node.IsKind(SyntaxKind.SimpleAssignmentExpression) || node.Left is not IdentifierNameSyntax target || node.Parent is not ExpressionStatementSyntax { Parent: BlockSyntax block } statement
            || block.Statements.IndexOf(statement) is var index && index < 1)
        {
            return null;
        }

        var name = target.Identifier.ValueText;
        var first = block.Statements[index - 1] switch
        {
            LocalDeclarationStatementSyntax { Declaration.Variables: [{ Initializer.Value: { } value } variable] } when variable.Identifier.ValueText == name && !IsDefault(value) => (SyntaxNode)value,
            ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax written } before } when written.Identifier.ValueText == name => before,
            _ => null,
        };
        return first is not null && !node.Right.DescendantTokens().Any(t => t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == name) && model.GetSymbolInfo(target, ct).Symbol is ILocalSymbol
            ? At(first, $"{name} gets another value in the next statement, before anything reads this one. Remove it.")
            : null;
    }

    private static bool IsDefault(ExpressionSyntax value) =>
        value is LiteralExpressionSyntax or DefaultExpressionSyntax or PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax } or MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Empty" };
}
