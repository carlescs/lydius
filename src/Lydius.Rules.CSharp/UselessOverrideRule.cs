using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overrides that do nothing but call the base method with the same arguments.
/// </summary>
[LydiusRule(
    "csharp/useless-override",
    FindingKind.Sast,
    "Override that only calls its base",
    Severity.Low,
    "Overrides that do nothing but call the base method with the same arguments.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1185",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessOverrideRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!node.Has(SyntaxKind.OverrideKeyword) || node.AttributeLists.Count > 0 || node.Has(SyntaxKind.SealedKeyword) || node.HasStructuredTrivia)
        {
            return null;
        }

        var expression = node.ExpressionBody?.Expression ?? node.Body?.Statements switch
        {
            [ReturnStatementSyntax { Expression: { } returned }] => returned,
            [ExpressionStatementSyntax statement] => statement.Expression,
            _ => null,
        };
        return expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } access } call && access.Name.Identifier.ValueText == node.Identifier.ValueText
            && call.ArgumentList.Arguments.Select(a => a.Expression.ToString()).SequenceEqual(node.ParameterList.Parameters.Select(p => p.Identifier.ValueText), StringComparer.Ordinal)
            && !node.ParameterList.Parameters.Any(p => p.Default is not null) && node.Identifier.ValueText is not ("GetHashCode" or "Equals")
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} only calls the method it overrides. Remove it.")
            : null;
    }
}
