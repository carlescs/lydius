using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Action route templates that start with <c>/</c> or <c>~/</c> in a controller with its own <c>[Route]</c>: the
/// controller's prefix is dropped.
/// </summary>
[LydiusRule(
    "csharp/absolute-action-route",
    FindingKind.Sast,
    "Action route that ignores the controller's",
    Severity.Low,
    "Action route templates that start with / or ~/ in a controller with its own [Route]: the controller's prefix is dropped.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6931",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AbsoluteActionRouteRule : CSharpNodeRule<AttributeSyntax>
{
    protected override RuleMatch? Check(AttributeSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.AttributeName(node) is "Route" or "HttpGet" or "HttpPost" or "HttpPut" or "HttpDelete" or "HttpPatch" && node.Parent?.Parent is MethodDeclarationSyntax { Parent: ClassDeclarationSyntax type } && Facts.HasAttribute(type.AttributeLists, "Route")
            && node.ArgumentList?.Arguments.FirstOrDefault(a => a.NameEquals is null)?.Expression is LiteralExpressionSyntax { Token.ValueText: ['/', ..] or ['~', '/', ..] } template
            ? At(template, $"This ignores the route of {type.Identifier.ValueText}. Make it relative, or move the action.")
            : null;
}
