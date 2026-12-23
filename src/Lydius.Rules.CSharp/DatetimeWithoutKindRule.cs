using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>new DateTime(…)</c> without a <c>DateTimeKind</c>: conversions guess whether it is local or UTC.
/// </summary>
[LydiusRule(
    "csharp/datetime-without-kind",
    FindingKind.Sast,
    "DateTime created without a kind",
    Severity.Low,
    "new DateTime(…) without a DateTimeKind: conversions guess whether it is local or UTC.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6562",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class DatetimeWithoutKindRule : CSharpNodeRule<BaseObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(BaseObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.Is(model.GetTypeInfo(node, ct).Type, "System.DateTime") && node.ArgumentList is { Arguments.Count: > 0 } arguments && !arguments.Arguments.Any(a => Facts.Is(Facts.TypeOf(a.Expression, model, ct), "System.DateTimeKind"))
            ? At(node, "Say whether this is UTC or local time, with a DateTimeKind.")
            : null;
}
