using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Strings declared outside a loop and extended with <c>+=</c> in it: every turn copies the whole string.
/// </summary>
[LydiusRule(
    "csharp/string-concatenation-in-loop",
    FindingKind.Sast,
    "String built with += in a loop",
    Severity.Low,
    "Strings declared outside a loop and extended with += in it: every turn copies the whole string.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1643",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class StringConcatenationInLoopRule : CSharpNodeRule<AssignmentExpressionSyntax>
{
    protected override RuleMatch? Check(AssignmentExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Left is not IdentifierNameSyntax name || !(node.IsKind(SyntaxKind.AddAssignmentExpression) || node.IsKind(SyntaxKind.SimpleAssignmentExpression)
                && node.Right is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } sum && Leftmost(sum) == name.Identifier.ValueText)
            || Facts.TypeOf(name, model, ct)?.SpecialType != SpecialType.System_String
            || node.Ancestors().TakeWhile(a => a is not (MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax)).FirstOrDefault(a => a is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax) is not { } loop
            || model.GetSymbolInfo(name, ct).Symbol?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct) is not { } declaration || loop.Span.Contains(declaration.Span))
        {
            return null;
        }

        // A loop that ends right after it appends copies the string once.
        return node.Parent?.Parent is BlockSyntax block && block.Statements.Last() is BreakStatementSyntax or ReturnStatementSyntax ? null
            : At(node, $"Every turn copies all of {name.Identifier.ValueText}. Append to a StringBuilder, or use string.Join.");
    }

    private static string? Leftmost(ExpressionSyntax expression) =>
        expression is BinaryExpressionSyntax binary ? Leftmost(binary.Left) : (expression as IdentifierNameSyntax)?.Identifier.ValueText;
}
