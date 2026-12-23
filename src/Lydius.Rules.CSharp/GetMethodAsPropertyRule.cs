using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public <c>GetName()</c> methods that take nothing and only give back a field.
/// </summary>
[LydiusRule(
    "csharp/get-method-as-property",
    FindingKind.Sast,
    "Get method that could be a property",
    Severity.Info,
    "Public GetName() methods that take nothing and only give back a field.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4049",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class GetMethodAsPropertyRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Has(SyntaxKind.PublicKeyword) && !node.Has(SyntaxKind.OverrideKeyword) && node.ParameterList.Parameters.Count == 0 && node.Arity == 0 && node.Identifier.ValueText is ['G', 'e', 't', >= 'A' and <= 'Z', ..] and var name && (node.ExpressionBody?.Expression ?? (node.Body?.Statements is [ReturnStatementSyntax only] ? only.Expression : null)) is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax })
        {
            return At(node, node.Identifier, $"Make it a property: {name[3..]}.");
        }

        return null;
    }
}
