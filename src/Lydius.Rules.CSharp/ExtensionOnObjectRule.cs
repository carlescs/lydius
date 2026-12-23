using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Extension methods for <c>object</c>: they show up on every value in the code base.
/// </summary>
[LydiusRule(
    "csharp/extension-on-object",
    FindingKind.Sast,
    "Extension method on object",
    Severity.Low,
    "Extension methods for object: they show up on every value in the code base.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4225",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ExtensionOnObjectRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Modifiers.Any(SyntaxKind.ThisKeyword) && node.Type is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.ObjectKeyword } ? At(node, "This shows up on every value. Extend a narrower type, or make it an ordinary method.") : null;
}
