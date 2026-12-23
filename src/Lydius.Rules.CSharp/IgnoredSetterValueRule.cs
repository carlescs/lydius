using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>set</c>, <c>init</c>, <c>add</c> and <c>remove</c> accessors with a body that never uses <c>value</c>: what the
/// caller assigns is lost.
/// </summary>
[LydiusRule(
    "csharp/ignored-setter-value",
    FindingKind.Sast,
    "Setter that ignores the new value",
    Severity.High,
    "set, init, add and remove accessors with a body that never uses value: what the caller assigns is lost.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3237",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class IgnoredSetterValueRule : CSharpNodeRule<AccessorDeclarationSyntax>
{
    protected override RuleMatch? Check(AccessorDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Kind() is SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration or SyntaxKind.AddAccessorDeclaration or SyntaxKind.RemoveAccessorDeclaration
            && ((SyntaxNode?)node.Body ?? node.ExpressionBody) is { } body && body is not BlockSyntax { Statements.Count: 0 }
            && !body.DescendantNodesAndSelf().Any(n => n is ThrowStatementSyntax or ThrowExpressionSyntax or IdentifierNameSyntax { Identifier.ValueText: "value" }) && node.Parent?.Parent is MemberDeclarationSyntax member && !member.Has(SyntaxKind.OverrideKeyword)
            ? At(node, node.Keyword, $"This {node.Keyword.ValueText} never uses value, so what the caller assigns is lost.")
            : null;
}
