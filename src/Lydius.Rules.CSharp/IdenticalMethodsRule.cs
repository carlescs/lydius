using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods of a class whose body, two statements or longer, is the same as an earlier method's.
/// </summary>
[LydiusRule(
    "csharp/identical-methods",
    FindingKind.Sast,
    "Two methods with the same body",
    Severity.Low,
    "Methods of a class whose body, two statements or longer, is the same as an earlier method's.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4144",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IdenticalMethodsRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Body is { Statements.Count: > 1 } body && node.Parent is TypeDeclarationSyntax type
            && type.Members.OfType<MethodDeclarationSyntax>().TakeWhile(m => m != node).FirstOrDefault(m => m.Body is { } other && other.Statements.Count == body.Statements.Count && SyntaxFactory.AreEquivalent(other, body, topLevel: false) && SameParameters(m, node)) is { } same
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} does the same as {same.Identifier.ValueText}. Call one from the other, or fix the copy.")
            : null;

    private static bool SameParameters(MethodDeclarationSyntax a, MethodDeclarationSyntax b) =>
        a.ParameterList.Parameters.Select(p => p.Type?.ToString() + p.Identifier.ValueText).SequenceEqual(b.ParameterList.Parameters.Select(p => p.Type?.ToString() + p.Identifier.ValueText), StringComparer.Ordinal);
}
