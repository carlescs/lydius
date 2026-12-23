using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Controller actions that bind a class from the request, in a controller without <c>[ApiController]</c>, and never
/// read <c>ModelState</c>.
/// </summary>
[LydiusRule(
    "csharp/model-state-not-checked",
    FindingKind.Sast,
    "Model validation result ignored",
    Severity.Medium,
    "Controller actions that bind a class from the request, in a controller without [ApiController], and never read ModelState.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6967",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ModelStateNotCheckedRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is ClassDeclarationSyntax type && type.Identifier.ValueText.EndsWith("Controller", StringComparison.Ordinal) && !Facts.HasAttribute(type.AttributeLists, "ApiController")
            && Facts.HasAttribute(node.AttributeLists, "HttpPost", "HttpPut", "HttpPatch") && node.ParameterList.Parameters.Any(p => p.Type is { } bound && model.GetTypeInfo(bound, ct).Type is { TypeKind: TypeKind.Class, SpecialType: SpecialType.None } model1 && model1.GetMembers().Any(m => m is IPropertySymbol property && property.GetAttributes().Length > 0))
            && !type.DescendantNodes().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText is "ModelState" or "TryValidateModel")
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} uses the input even when it is not valid. Check ModelState.IsValid, or add [ApiController].")
            : null;
}
