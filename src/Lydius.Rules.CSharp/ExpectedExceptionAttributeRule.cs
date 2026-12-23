using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[ExpectedException]</c> passes whichever line of the test throws; <c>Assert.ThrowsException</c> checks one
/// call.
/// </summary>
[LydiusRule(
    "csharp/expected-exception-attribute",
    FindingKind.Sast,
    "[ExpectedException]",
    Severity.Low,
    "[ExpectedException] passes whichever line of the test throws; Assert.ThrowsException checks one call.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3431",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class ExpectedExceptionAttributeRule : CSharpNodeRule<AttributeSyntax>
{
    protected override RuleMatch? Check(AttributeSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.AttributeName(node) == "ExpectedException" ? At(node, "The test passes whichever line throws. Assert the one call that should.") : null;
}
