using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>protected</c> members a sealed class declares itself: nothing can derive from it to use them.
/// </summary>
[LydiusRule(
    "csharp/protected-in-sealed",
    FindingKind.Sast,
    "Protected member of a sealed class",
    Severity.Low,
    "protected members a sealed class declares itself: nothing can derive from it to use them.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2156",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ProtectedInSealedRule : CSharpNodeRule<MemberDeclarationSyntax>
{
    protected override RuleMatch? Check(MemberDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is TypeDeclarationSyntax type && type.Has(SyntaxKind.SealedKeyword) && node.Has(SyntaxKind.ProtectedKeyword) && !node.Modifiers.Any(m => m.Kind() is SyntaxKind.OverrideKeyword or SyntaxKind.InternalKeyword)
            && node.Modifiers.First(m => m.IsKind(SyntaxKind.ProtectedKeyword)) is var modifier
            ? At(node, modifier, "Nothing can derive from a sealed class. Make this member private.")
            : null;
}
