using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public actions of <c>[ApiController]</c> classes with a <c>[Route]</c> but no <c>[HttpGet]</c>,
/// <c>[HttpPost]</c>…: they answer every method.
/// </summary>
[LydiusRule(
    "csharp/action-without-verb",
    FindingKind.Sast,
    "API action without an HTTP method",
    Severity.Low,
    "Public actions of [ApiController] classes with a [Route] but no [HttpGet], [HttpPost]…: they answer every method.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6965",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ActionWithoutVerbRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is ClassDeclarationSyntax type && Facts.HasAttribute(type.AttributeLists, "ApiController") && node.Has(SyntaxKind.PublicKeyword) && Facts.HasAttribute(node.AttributeLists, "Route")
            && !node.AttributeLists.SelectMany(l => l.Attributes).Any(a => Facts.AttributeName(a) is ['H', 't', 't', 'p', ..] or "AcceptVerbs" or "NonAction")
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} answers GET, POST and every other method. Say which, for example with [HttpGet].")
            : null;
}
