using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>new HttpClient()</c> in a controller action or Minimal API handler: each one opens its own connections, and the
/// machine runs out of ports under load.
/// </summary>
[LydiusRule(
    "csharp/http-client-per-request",
    FindingKind.Sast,
    "HttpClient created for each request",
    Severity.Medium,
    "new HttpClient() in a controller action or Minimal API handler: each one opens its own connections, and the machine runs out of ports under load.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6962",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class HttpClientPerRequestRule : CSharpNodeRule<BaseObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(BaseObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList is null or { Arguments.Count: 0 } && Facts.Is(model.GetTypeInfo(node, ct).Type, "System.Net.Http.HttpClient")
            && node.Ancestors().Any(a => a is MethodDeclarationSyntax { Parent: ClassDeclarationSyntax type } && (type.Identifier.ValueText.EndsWith("Controller", StringComparison.Ordinal) || Facts.HasAttribute(type.AttributeLists, "ApiController"))
                || a is AnonymousFunctionExpressionSyntax { Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax map } } && Facts.CalledName(map) is "MapGet" or "MapPost" or "MapPut" or "MapDelete" or "MapPatch")
            ? At(node, "Get clients from IHttpClientFactory, which shares their connections.")
            : null;
}
