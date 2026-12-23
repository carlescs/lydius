using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public <c>extern</c> methods: wrap them, so that arguments and errors are checked in one place.
/// </summary>
[LydiusRule(
    "csharp/public-native-method",
    FindingKind.Sast,
    "Native method that anybody can call",
    Severity.Low,
    "Public extern methods: wrap them, so that arguments and errors are checked in one place.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4200",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class PublicNativeMethodRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.ExternKeyword) && node.Has(SyntaxKind.PublicKeyword) && node.Ancestors().OfType<TypeDeclarationSyntax>().All(t => t.Has(SyntaxKind.PublicKeyword)) ? At(node, node.Identifier, "Make it private, and check arguments and errors in a method around it.") : null;
}
