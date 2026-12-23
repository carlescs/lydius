using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ToLowerInvariant()</c> before a comparison: a few letters do not come back from lower case. Upper case, or a
/// comparison that ignores case, is safe.
/// </summary>
[LydiusRule(
    "csharp/lowercase-normalization",
    FindingKind.Sast,
    "Text lowered to compare it",
    Severity.Info,
    "ToLowerInvariant() before a comparison: a few letters do not come back from lower case. Upper case, or a comparison that ignores case, is safe.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4040",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LowercaseNormalizationRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) == "ToLowerInvariant" && node.ArgumentList.Arguments.Count == 0 && node.Parent is BinaryExpressionSyntax or SwitchStatementSyntax or SwitchExpressionSyntax or IsPatternExpressionSyntax ? At(node, "Compare with StringComparison.OrdinalIgnoreCase.") : null;
}
