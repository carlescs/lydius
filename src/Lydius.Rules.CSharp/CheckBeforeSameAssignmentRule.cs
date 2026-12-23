using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>if (x != value) x = value;</c> on a local or field: assigning alone gives the same result (property setters,
/// which may do more, are left out).
/// </summary>
[LydiusRule(
    "csharp/check-before-same-assignment",
    FindingKind.Sast,
    "Check before assigning the same value",
    Severity.Info,
    "if (x != value) x = value; on a local or field: assigning alone gives the same result (property setters, which may do more, are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3440",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CheckBeforeSameAssignmentRule : CSharpNodeRule<IfStatementSyntax>
{
    protected override RuleMatch? Check(IfStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node is { Else: null, Condition: BinaryExpressionSyntax { RawKind: (int)SyntaxKind.NotEqualsExpression } check } && Facts.Statements(node.Statement) is [ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } set }]
            && (Expressions.AreSame(check.Left, set.Left) && Expressions.AreSame(check.Right, set.Right) || Expressions.AreSame(check.Right, set.Left) && Expressions.AreSame(check.Left, set.Right))
            && model.GetSymbolInfo(set.Left, ct).Symbol is ILocalSymbol or IFieldSymbol
            ? At(check, "Assigning without the check gives the same result. Remove the if.")
            : null;
}
