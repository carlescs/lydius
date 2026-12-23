using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Written as initial values, the class needs no check on every access.
/// </summary>
[LydiusRule(
    "csharp/static-constructor",
    FindingKind.Sast,
    "Static constructor that only sets fields",
    Severity.Info,
    "Written as initial values, the class needs no check on every access.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3963",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class StaticConstructorRule : CSharpNodeRule<ConstructorDeclarationSyntax>
{
    protected override RuleMatch? Check(ConstructorDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.StaticKeyword) && node.Body is { Statements.Count: > 0 } body && body.Statements.All(s => s is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax } }) ? At(node, node.Identifier, "Give the fields their values where they are declared, and remove it.") : null;
}
