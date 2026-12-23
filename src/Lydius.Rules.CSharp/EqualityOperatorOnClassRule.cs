using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>operator ==</c> on classes that are neither records nor comparable: readers expect it to compare references.
/// </summary>
[LydiusRule(
    "csharp/equality-operator-on-class",
    FindingKind.Sast,
    "== overloaded on a class",
    Severity.Low,
    "operator == on classes that are neither records nor comparable: readers expect it to compare references.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3875",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EqualityOperatorOnClassRule : CSharpNodeRule<OperatorDeclarationSyntax>
{
    protected override RuleMatch? Check(OperatorDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.OperatorToken.IsKind(SyntaxKind.EqualsEqualsToken) && node.Parent is ClassDeclarationSyntax type && !(type.BaseList?.Types.Any(t => t.Type.ToString().Contains("IEquatable", StringComparison.Ordinal) || t.Type.ToString().Contains("IComparable", StringComparison.Ordinal)) ?? false)
            ? At(node, node.OperatorToken, $"Readers expect == to compare references of a class. Use Equals, or make {type.Identifier.ValueText} a record.")
            : null;
}
