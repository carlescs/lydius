using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private or static methods without parameters whose whole body returns a literal.
/// </summary>
[LydiusRule(
    "csharp/constant-method",
    FindingKind.Sast,
    "Method that returns a constant",
    Severity.Info,
    "Private or static methods without parameters whose whole body returns a literal.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3400",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConstantMethodRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.ParameterList.Parameters.Count == 0 && node.AttributeLists.Count == 0 && (node.Has(SyntaxKind.StaticKeyword) || Facts.IsPrivate(node)) && node.ExplicitInterfaceSpecifier is null
            && (node.ExpressionBody?.Expression ?? (node.Body?.Statements is [ReturnStatementSyntax { Expression: { } returned }] ? returned : null)) is LiteralExpressionSyntax { RawKind: not (int)SyntaxKind.NullLiteralExpression })
        {
            return At(node, node.Identifier, $"{node.Identifier.ValueText} always returns the same value. Make it a constant.");
        }

        return null;
    }
}
