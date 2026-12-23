using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>DateTime.Now</c> and <c>new DateTime(…)</c>, where a <c>DateTimeOffset</c> says which moment is meant.
/// </summary>
[LydiusRule(
    "csharp/prefer-datetimeoffset",
    FindingKind.Sast,
    "DateTime where the time zone gets lost",
    Severity.Info,
    "DateTime.Now and new DateTime(…), where a DateTimeOffset says which moment is meant.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6566",
    Group = "Dates",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PreferDatetimeoffsetRule : CSharpNodeRule<ExpressionSyntax>
{
    protected override RuleMatch? Check(ExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Now" } access && access.Expression.ToString() is "DateTime" or "System.DateTime" || node is ObjectCreationExpressionSyntax { Type: var type } && type.ToString() is "DateTime" or "System.DateTime" ? At(node, "Use DateTimeOffset, which says which moment is meant.") : null;
}
