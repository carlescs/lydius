using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>TZConvert.GetTimeZoneInfo(…)</c>: <c>TimeZoneInfo.FindSystemTimeZoneById</c> knows both kinds of name since
/// .NET 6.
/// </summary>
[LydiusRule(
    "csharp/time-zone-converter",
    FindingKind.Sast,
    "TimeZoneConverter package",
    Severity.Info,
    "TZConvert.GetTimeZoneInfo(…): TimeZoneInfo.FindSystemTimeZoneById knows both kinds of name since .NET 6.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6575",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class TimeZoneConverterRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "TZConvert" } } ? At(node, "TimeZoneInfo.FindSystemTimeZoneById knows both kinds of name itself.") : null;
}
