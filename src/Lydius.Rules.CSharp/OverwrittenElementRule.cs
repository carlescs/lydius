using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Two statements in a row that set the same element (<c>map[key] = a; map[key] = b;</c>) or the same field or
/// property (<c>x.Name = a; x.Name = b;</c>): the first value is overwritten before anything can read it (CWE-563),
/// which usually means the key or member of one of them is wrong. Targets whose receiver or index has side effects,
/// and second values that read the target, are left alone.
/// </summary>
[LydiusRule(
    "csharp/overwritten-element",
    FindingKind.Sast,
    "Value overwritten at once",
    Severity.Medium,
    "Consecutive statements that set the same element, field or property, so the first value is never used.",
    HelpUri = "https://cwe.mitre.org/data/definitions/563.html",
    Group = "Reliability")]
public sealed class OverwrittenElementRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var block in root.DescendantNodes().OfType<BlockSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            for (var i = 0; i + 1 < block.Statements.Count; i++)
            {
                if (Assignment(block.Statements[i]) is { } first
                    && Assignment(block.Statements[i + 1]) is { } second
                    && first.Left is ElementAccessExpressionSyntax or MemberAccessExpressionSyntax
                    && Expressions.IsSideEffectFree(first.Left)
                    && Expressions.AreSame(first.Left, second.Left)
                    && !second.Right.DescendantNodesAndSelf().Any(n => Expressions.AreSame(n, first.Left)))
                {
                    yield return new RuleMatch(
                        first,
                        $"'{first.Left}' is set here and set again by the next statement, so this value is never used (CWE-563). Check the key or member of one of the two assignments.");
                }
            }
        }
    }

    private static AssignmentExpressionSyntax? Assignment(StatementSyntax statement) =>
        statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }
        && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
            ? assignment
            : null;
}
