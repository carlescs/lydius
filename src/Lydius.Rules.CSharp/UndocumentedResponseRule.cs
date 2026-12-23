using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// API actions that return <c>IActionResult</c> with a value and have no <c>[ProducesResponseType]</c>: OpenAPI does
/// not show the type.
/// </summary>
[LydiusRule(
    "csharp/undocumented-response",
    FindingKind.Sast,
    "Action that does not say what it returns",
    Severity.Info,
    "API actions that return IActionResult with a value and have no [ProducesResponseType]: OpenAPI does not show the type.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6968",
    Group = "ASP.NET",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UndocumentedResponseRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.PublicKeyword) && node.ReturnType.ToString() is "IActionResult" or "ActionResult" or "Task<IActionResult>" or "Task<ActionResult>" && node.Parent is ClassDeclarationSyntax type && Facts.HasAttribute(type.AttributeLists, "ApiController") && !Mentions(type.AttributeLists) && !Mentions(node.AttributeLists)
            && node.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i => i.Expression is IdentifierNameSyntax { Identifier.ValueText: "Ok" or "Created" or "CreatedAtAction" or "CreatedAtRoute" or "Accepted" } && i.ArgumentList.Arguments.Count > 0) ? At(node, node.Identifier, "OpenAPI does not show what it gives. Return ActionResult<T>, or add [ProducesResponseType].") : null;

    private static bool Mentions(SyntaxList<AttributeListSyntax> lists) => lists.SelectMany(l => l.Attributes).Any(a => Facts.AttributeName(a).Contains("Produces", StringComparison.Ordinal) || Facts.AttributeName(a).Contains("SwaggerResponse", StringComparison.Ordinal));
}
