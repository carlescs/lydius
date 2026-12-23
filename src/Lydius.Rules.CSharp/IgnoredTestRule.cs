using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[Ignore]</c> without a reason: nobody knows when the test can run again.
/// </summary>
[LydiusRule(
    "csharp/ignored-test",
    FindingKind.Sast,
    "Test skipped without a reason",
    Severity.Low,
    "[Ignore] without a reason: nobody knows when the test can run again.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1607",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class IgnoredTestRule : CSharpNodeRule<AttributeSyntax>
{
    protected override RuleMatch? Check(AttributeSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.AttributeName(node) == "Ignore" && node.Parent?.Parent is MethodDeclarationSyntax or ClassDeclarationSyntax && node.ArgumentList is null or { Arguments.Count: 0 }
            && node.Parent?.Parent is MemberDeclarationSyntax owner && owner.AttributeLists.SelectMany(l => l.Attributes).Any(a => Facts.AttributeName(a).StartsWith("Test", StringComparison.Ordinal))
            ? At(node, "Say why the test is skipped, or fix it.")
            : null;
}
