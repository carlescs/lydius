using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>++</c> and <c>--</c> mixed with other operators or in arguments (array indexes are left out): the order of
/// evaluation decides the result.
/// </summary>
[LydiusRule(
    "csharp/increment-in-expression",
    FindingKind.Sast,
    "++ or -- inside another expression",
    Severity.Low,
    "++ and -- mixed with other operators or in arguments (array indexes are left out): the order of evaluation decides the result.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-881",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class IncrementInExpressionRule : CSharpNodeRule<ExpressionSyntax>
{
    protected override RuleMatch? Check(ExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression
            && node.Parent is ArgumentSyntax { Parent: ArgumentListSyntax } or BinaryExpressionSyntax { RawKind: not ((int)SyntaxKind.LessThanExpression or (int)SyntaxKind.GreaterThanExpression) }
            ? At(node, "Put this on a line of its own, so nobody has to work out when it happens.")
            : null;
}
