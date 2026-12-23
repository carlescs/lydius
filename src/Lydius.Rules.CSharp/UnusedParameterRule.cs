using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Parameters of private methods and local functions that the body never names (event handlers, and names that start
/// with <c>_</c>, are left out).
/// </summary>
[LydiusRule(
    "csharp/unused-parameter",
    FindingKind.Sast,
    "Unused parameter of a private method",
    Severity.Low,
    "Parameters of private methods and local functions that the body never names (event handlers, and names that start with _, are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1172",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedParameterRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct)
    {
        var (body, isPrivate, name) = node.Parent?.Parent switch
        {
            MethodDeclarationSyntax method when method.AttributeLists.Count == 0 && !method.Has(SyntaxKind.PartialKeyword) && method.ExplicitInterfaceSpecifier is null => ((SyntaxNode?)method.Body ?? method.ExpressionBody, Facts.IsPrivate(method), method.Identifier.ValueText),
            LocalFunctionStatementSyntax local => ((SyntaxNode?)local.Body ?? local.ExpressionBody, true, local.Identifier.ValueText),
            _ => (null, false, string.Empty),
        };
        if (body is null || !isPrivate || node.Identifier.ValueText.StartsWith('_') || node.AttributeLists.Count > 0 || node.Modifiers.Any(SyntaxKind.ThisKeyword)
            || body.DescendantNodes().All(n => n is ThrowStatementSyntax) && body.ChildNodes().Any() is false || body is ArrowExpressionClauseSyntax { Expression: ThrowExpressionSyntax } || name == "Main")
        {
            return null;
        }

        var isUsed = body.DescendantTokens().Any(t => t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == node.Identifier.ValueText);
        var isDelegate = node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { } type && type.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Any(i => i.Identifier.ValueText == name && i.Parent is not InvocationExpressionSyntax && !(i.Parent is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax call } access && call.Expression == access));
        return !isUsed && !isDelegate ? At(node, node.Identifier, $"{name} never uses {node.Identifier.ValueText}. Remove the parameter.") : null;
    }
}
