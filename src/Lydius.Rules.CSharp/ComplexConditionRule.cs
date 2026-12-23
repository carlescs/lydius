using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Expressions with more <c>&amp;&amp;</c>, <c>||</c> and <c>?:</c> than the project's maximum (3 unless the project
/// sets another).
/// </summary>
[LydiusRule(
    "csharp/complex-condition",
    FindingKind.Sast,
    "Condition with too many operators",
    Severity.Low,
    "Expressions with more &&, || and ?: than the project's maximum (3 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1067",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum operators", "Expressions with more logical operators than this are reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class ComplexConditionRule(RuleParameters? parameters = null) : CSharpNodeRule<ExpressionSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(ExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!IsLogical(node) || node.Ancestors().TakeWhile(a => a is ExpressionSyntax and not AnonymousFunctionExpressionSyntax).Any(IsLogical))
        {
            return null;
        }

        var operators = node.DescendantNodesAndSelf(n => n is ExpressionSyntax and not AnonymousFunctionExpressionSyntax).Count(IsLogical);
        return operators > maximum ? At(node, $"This condition has {operators} logical operators, more than the {maximum} allowed. Name its parts with variables or methods.") : null;
    }

    private static bool IsLogical(SyntaxNode node) =>
        node.IsKind(SyntaxKind.LogicalAndExpression) || node.IsKind(SyntaxKind.LogicalOrExpression) || node.IsKind(SyntaxKind.ConditionalExpression);
}
