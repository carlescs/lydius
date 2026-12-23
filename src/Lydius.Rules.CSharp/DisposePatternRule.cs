using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Unsealed classes that implement <c>IDisposable</c> themselves and own a finalizer or can be derived from, without
/// a <c>protected virtual void Dispose(bool)</c>.
/// </summary>
[LydiusRule(
    "csharp/dispose-pattern",
    FindingKind.Sast,
    "Incomplete dispose pattern",
    Severity.Low,
    "Unsealed classes that implement IDisposable themselves and own a finalizer or can be derived from, without a protected virtual void Dispose(bool).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3881",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class DisposePatternRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.BaseList?.Types.Any(t => Expressions.NameOf(t.Type) == "IDisposable") == true && !node.Modifiers.Any(m => m.Kind() is SyntaxKind.SealedKeyword or SyntaxKind.StaticKeyword) && !Facts.IsPartial(node)
            && !node.Members.OfType<MethodDeclarationSyntax>().Any(m => m.Identifier.ValueText is "Dispose" && m.ParameterList.Parameters.Count == 1)
            ? At(node, node.Identifier, $"Classes derived from {node.Identifier.ValueText} have no safe way to release what they add. Seal it, or add protected virtual void Dispose(bool).")
            : null;
}
