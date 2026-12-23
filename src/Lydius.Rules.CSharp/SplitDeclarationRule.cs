using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>int a; a = 1;</c>, where <c>int a = 1;</c> says it.
/// </summary>
[LydiusRule(
    "csharp/split-declaration",
    FindingKind.Sast,
    "Variable declared on one line and set on the next",
    Severity.Info,
    "int a; a = 1;, where int a = 1; says it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-9414",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class SplitDeclarationRule : CSharpNodeRule<LocalDeclarationStatementSyntax>
{
    protected override RuleMatch? Check(LocalDeclarationStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Declaration.Variables is [{ Initializer: null, Identifier.ValueText: var name }] && node.Parent is BlockSyntax block && block.Statements.IndexOf(node) is var index && index + 1 < block.Statements.Count && block.Statements[index + 1] is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax left } assignment } && left.Identifier.ValueText == name && !assignment.Right.DescendantNodes().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText == name) ? At(node, "Give it its value here.") : null;
}
