using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Test methods that are not <c>public</c>, or are <c>async void</c>: the runner skips them or misses their failures
/// (xUnit runs non-public ones only with an analyzer error).
/// </summary>
[LydiusRule(
    "csharp/invalid-test-signature",
    FindingKind.Sast,
    "Test method that cannot run",
    Severity.Medium,
    "Test methods that are not public, or are async void: the runner skips them or misses their failures (xUnit runs non-public ones only with an analyzer error).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3433",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class InvalidTestSignatureRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.IsTest(node) && (!node.Has(SyntaxKind.PublicKeyword) || node.Has(SyntaxKind.AsyncKeyword) && node.ReturnType.ToString() == "void"))
        {
            return At(node, node.Identifier, $"{node.Identifier.ValueText} is {(node.Has(SyntaxKind.PublicKeyword) ? "async void, so its failures are missed. Return Task" : "not public, so the runner skips it. Make it public")}.");
        }

        return null;
    }
}
