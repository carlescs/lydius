using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[ApiController]</c> classes that derive from <c>Controller</c> and return no view: <c>ControllerBase</c> is
/// what they need.
/// </summary>
[LydiusRule(
    "csharp/api-controller-base",
    FindingKind.Sast,
    "API controller with view support",
    Severity.Info,
    "[ApiController] classes that derive from Controller and return no view: ControllerBase is what they need.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6961",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ApiControllerBaseRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.HasAttribute(node.AttributeLists, "ApiController") && node.BaseList?.Types.FirstOrDefault() is { } parent && Expressions.NameOf(parent.Type) == "Controller"
            && !node.DescendantNodes().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText is "View" or "PartialView" or "ViewComponent" or "Json" or "ViewBag" or "ViewData" or "TempData")
            ? At(parent, "This API returns no views. Derive from ControllerBase.")
            : null;
}
