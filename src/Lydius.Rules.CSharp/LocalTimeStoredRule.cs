using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>DateTime.Now</c>, <c>DateTime.Today</c> and <c>DateTimeOffset.Now</c>: local times jump with daylight saving,
/// and tests cannot set them.
/// </summary>
[LydiusRule(
    "csharp/local-time-stored",
    FindingKind.Sast,
    "Local time instead of UTC",
    Severity.Low,
    "DateTime.Now, DateTime.Today and DateTimeOffset.Now: local times jump with daylight saving, and tests cannot set them.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6563",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LocalTimeStoredRule : CSharpNodeRule<MemberAccessExpressionSyntax>
{
    protected override RuleMatch? Check(MemberAccessExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Name.Identifier.ValueText is "Now" or "Today" && model.GetSymbolInfo(node, ct).Symbol is IPropertySymbol { ContainingType: { } type } && (Facts.Is(type, "System.DateTime") || Facts.Is(type, "System.DateTimeOffset"))
            ? At(node, "Local time jumps with daylight saving. Use UtcNow, or an injected TimeProvider.")
            : null;
}
