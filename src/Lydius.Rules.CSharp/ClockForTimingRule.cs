using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Durations computed from two readings of <c>DateTime.Now</c> or <c>UtcNow</c>: the clock can be set back or jump;
/// <c>Stopwatch</c> cannot.
/// </summary>
[LydiusRule(
    "csharp/clock-for-timing",
    FindingKind.Sast,
    "Clock used to measure time",
    Severity.Low,
    "Durations computed from two readings of DateTime.Now or UtcNow: the clock can be set back or jump; Stopwatch cannot.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6561",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ClockForTimingRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.SubtractExpression) && IsClock(node.Left) && node.Right is IdentifierNameSyntax start && node.FirstAncestorOrSelf<MemberDeclarationSyntax>() is { } member
            && member.DescendantNodes().OfType<VariableDeclaratorSyntax>().Any(v => v.Identifier.ValueText == start.Identifier.ValueText && v.Initializer is { } value && IsClock(value.Value))
            ? At(node, "The clock can change between the two readings. Use Stopwatch.GetTimestamp() and GetElapsedTime().")
            : null;

    private static bool IsClock(ExpressionSyntax expression) =>
        expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Now" or "UtcNow" } access && Expressions.NameOf(access.Expression) is "DateTime" or "DateTimeOffset";
}
