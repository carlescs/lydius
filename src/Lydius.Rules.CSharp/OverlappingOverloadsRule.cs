using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A method with default values next to an overload without those parameters: calls without them take the overload,
/// and the defaults are never used.
/// </summary>
[LydiusRule(
    "csharp/overlapping-overloads",
    FindingKind.Sast,
    "Default that an overload hides",
    Severity.Low,
    "A method with default values next to an overload without those parameters: calls without them take the overload, and the defaults are never used.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3427",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class OverlappingOverloadsRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is TypeDeclarationSyntax type && node.ParameterList.Parameters is var mine && mine.IndexOf(p => p.Default is not null) is >= 0 and var first && type.Members.OfType<MethodDeclarationSyntax>().FirstOrDefault(o => o != node && o.Identifier.ValueText == node.Identifier.ValueText && o.Arity == node.Arity && o.ParameterList.Parameters is var other && other.Count >= first && other.Count < mine.Count && other.Zip(mine).All(p => SyntaxFactory.AreEquivalent(p.First.Type, p.Second.Type))) is { } overload
            ? At(node, node.Identifier, $"Calls with {overload.ParameterList.Parameters.Count} arguments take the overload on line {overload.GetLocation().GetLineSpan().StartLinePosition.Line + 1}, so this default is never used.") : null;
}
