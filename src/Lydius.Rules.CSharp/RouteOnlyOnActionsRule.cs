using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A template on <c>[HttpGet("…")]</c> in a controller without <c>[Route]</c>: its other actions follow the
/// conventional routes.
/// </summary>
[LydiusRule(
    "csharp/route-only-on-actions",
    FindingKind.Sast,
    "Routes on the actions and none on the controller",
    Severity.Low,
    "A template on [HttpGet(\"…\")] in a controller without [Route]: its other actions follow the conventional routes.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6934",
    Group = "ASP.NET",
    IsCodeSmell = true)]
public sealed class RouteOnlyOnActionsRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Identifier.ValueText.EndsWith("Controller", StringComparison.Ordinal) && !Facts.IsPartial(node) && !node.AttributeLists.SelectMany(l => l.Attributes).Any(a => Facts.AttributeName(a).Contains("Route", StringComparison.Ordinal) || Facts.AttributeName(a) is "Area" or "ApiController") && node.BaseList?.Types.FirstOrDefault()?.Type.ToString() is "Controller" or "ControllerBase"
            && node.Members.OfType<MethodDeclarationSyntax>().Where(m => m.Has(SyntaxKind.PublicKeyword)).ToList() is { Count: > 1 } actions && actions.Exists(HasTemplate) && !actions.TrueForAll(HasTemplate) ? At(node, node.Identifier, "Some actions have a route of their own and the others follow the convention. Add [Route] here.") : null;

    private static bool HasTemplate(MethodDeclarationSyntax action) => action.AttributeLists.SelectMany(l => l.Attributes).Any(a => Facts.AttributeName(a) == "Route" || Facts.AttributeName(a).StartsWith("Http", StringComparison.Ordinal) && a.ArgumentList?.Arguments.Any(x => x.NameEquals is null) == true);
}
