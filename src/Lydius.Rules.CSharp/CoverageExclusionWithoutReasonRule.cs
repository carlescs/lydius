using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[ExcludeFromCodeCoverage]</c> without a <c>Justification</c>.
/// </summary>
[LydiusRule(
    "csharp/coverage-exclusion-without-reason",
    FindingKind.Sast,
    "Coverage exclusion without a reason",
    Severity.Info,
    "[ExcludeFromCodeCoverage] without a Justification.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6513",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CoverageExclusionWithoutReasonRule : CSharpNodeRule<AttributeSyntax>
{
    protected override RuleMatch? Check(AttributeSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.AttributeName(node) == "ExcludeFromCodeCoverage" && node.ArgumentList is null or { Arguments.Count: 0 } ? At(node, "Say why this is not tested: Justification = \"…\".") : null;
}
