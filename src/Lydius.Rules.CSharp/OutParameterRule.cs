using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>out</c> and <c>ref</c> parameters of public methods. <c>Try…</c> methods and <c>Deconstruct</c> are left out.
/// </summary>
[LydiusRule(
    "csharp/out-parameter",
    FindingKind.Sast,
    "Public method with out or ref",
    Severity.Info,
    "out and ref parameters of public methods. Try… methods and Deconstruct are left out.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3874",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class OutParameterRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Modifiers.Any(m => m.IsKind(SyntaxKind.RefKeyword) || m.IsKind(SyntaxKind.OutKeyword)) && node.Parent?.Parent is MethodDeclarationSyntax method && method.Has(SyntaxKind.PublicKeyword) && !method.Has(SyntaxKind.OverrideKeyword) && !method.Identifier.ValueText.StartsWith("Try", StringComparison.Ordinal) && method.Identifier.ValueText != "Deconstruct" ? At(node, "Return the value, or a tuple or record with several.") : null;
}
