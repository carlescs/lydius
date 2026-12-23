using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Request.Form["a"]</c>, <c>Request.Query["a"]</c> and <c>Request.Headers["a"]</c>, where a parameter is
/// converted and checked.
/// </summary>
[LydiusRule(
    "csharp/raw-request-data",
    FindingKind.Sast,
    "Request read by hand in a controller",
    Severity.Info,
    "Request.Form[\"a\"], Request.Query[\"a\"] and Request.Headers[\"a\"], where a parameter is converted and checked.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6932",
    Group = "ASP.NET",
    IsCodeSmell = true)]
public sealed class RawRequestDataRule : CSharpNodeRule<ElementAccessExpressionSyntax>
{
    protected override RuleMatch? Check(ElementAccessExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression.ToString() is ("Request.Form" or "Request.Query" or "Request.Headers" or "Request.RouteValues") and var source && node.Parent is not AssignmentExpressionSyntax && node.FirstAncestorOrSelf<ClassDeclarationSyntax>() is { } type && type.Identifier.ValueText.EndsWith("Controller", StringComparison.Ordinal) ? At(node, $"Take it as a parameter with [From{source[8..].Replace("RouteValues", "Route", StringComparison.Ordinal).Replace("Headers", "Header", StringComparison.Ordinal)}], which converts and checks it.") : null;
}
