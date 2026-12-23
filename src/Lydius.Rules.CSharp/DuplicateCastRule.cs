using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>if (x is T)</c> whose body casts <c>x</c> to <c>T</c>: a pattern (<c>x is T t</c>) does both at once.
/// </summary>
[LydiusRule(
    "csharp/duplicate-cast",
    FindingKind.Sast,
    "Type checked, then cast again",
    Severity.Low,
    "if (x is T) whose body casts x to T: a pattern (x is T t) does both at once.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3247",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class DuplicateCastRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.IsExpression) && node.Left is IdentifierNameSyntax or MemberAccessExpressionSyntax && node.Parent is IfStatementSyntax or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalAndExpression }
            && node.Ancestors().OfType<IfStatementSyntax>().FirstOrDefault(i => i.Condition.Span.Contains(node.Span)) is { } statement
            && statement.Statement.DescendantNodes().Any(n => n is CastExpressionSyntax cast && Expressions.AreSame(cast.Type, node.Right) && Expressions.AreSame(cast.Expression, node.Left)
                || n is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AsExpression } other && Expressions.AreSame(other.Right, node.Right) && Expressions.AreSame(other.Left, node.Left))
            ? At(node, $"The body casts this again. Write {node.Left} is {node.Right} name, and use the name.")
            : null;
}
