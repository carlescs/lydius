using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Cross-site request forgery protection turned off (CWE-352): <c>[IgnoreAntiforgeryToken]</c> on MVC
/// controllers, Razor pages or state-changing actions (High, or Medium on <c>[ApiController]</c>), and
/// <c>.DisableAntiforgery()</c> on non-GET Minimal API endpoints (Medium).
/// </summary>
[LydiusRule(
    "csharp/csrf-disabled",
    FindingKind.Sast,
    "CSRF validation disabled",
    Severity.High,
    "[IgnoreAntiforgeryToken] on MVC controllers, Razor pages or state-changing actions (Medium on [ApiController]), and DisableAntiforgery() on non-GET endpoints (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/352.html",
    Group = "Authentication and sessions",
    IsSecurityHotspot = true)]
public sealed class CsrfDisabledRule : ICSharpRule
{
    private const string IgnoreAttribute = "Microsoft.AspNetCore.Mvc.IgnoreAntiforgeryTokenAttribute";

    private static readonly string[] SafeVerbAttributes =
    [
        "HttpGet", "HttpGetAttribute",
        "HttpHead", "HttpHeadAttribute",
        "HttpOptions", "HttpOptionsAttribute",
    ];

    private static readonly string[] UnsafeVerbAttributes =
    [
        "HttpPost", "HttpPostAttribute",
        "HttpPut", "HttpPutAttribute",
        "HttpDelete", "HttpDeleteAttribute",
        "HttpPatch", "HttpPatchAttribute",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            var match = node switch
            {
                AttributeSyntax attribute => CheckAttribute(attribute, model, ct),
                InvocationExpressionSyntax invocation => CheckDisableCall(invocation, model, ct),
                _ => null,
            };

            if (match is not null)
            {
                yield return match;
            }
        }
    }

    private static RuleMatch? CheckAttribute(AttributeSyntax attribute, SemanticModel model, CancellationToken ct)
    {
        if (TypeRef.FromSyntax(attribute.Name)?.Name is not ("IgnoreAntiforgeryToken" or "IgnoreAntiforgeryTokenAttribute"))
        {
            return null;
        }

        var attrType = model.GetTypeInfo(attribute, ct).Type;
        if (TypeRef.From(attrType) is { IsResolved: true } resolved && !resolved.Is(IgnoreAttribute))
        {
            return null;
        }

        var owner = attribute.Parent?.Parent;
        if (owner is MethodDeclarationSyntax method
            && WebEndpoint.HasAttribute(method.AttributeLists, SafeVerbAttributes)
            && !WebEndpoint.HasAttribute(method.AttributeLists, UnsafeVerbAttributes))
        {
            return null;
        }

        var enclosingClass = attribute.FirstAncestorOrSelf<ClassDeclarationSyntax>();
        var isApiController = enclosingClass is not null
            && WebEndpoint.HasAttribute(enclosingClass.AttributeLists, "ApiController", "ApiControllerAttribute");

        return isApiController
            ? new RuleMatch(
                attribute,
                "[IgnoreAntiforgeryToken] disables CSRF validation on an API controller (CWE-352). Ensure this endpoint does not accept cookie authentication, or keep antiforgery enabled.",
                Severity.Medium)
            : new RuleMatch(
                attribute,
                "[IgnoreAntiforgeryToken] disables CSRF validation, letting other sites submit authenticated browser requests (CWE-352). Validate antiforgery tokens on cookie-authenticated endpoints.");
    }

    private static RuleMatch? CheckDisableCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (invocation.ArgumentList.Arguments.Count != 0
            || CallTarget.Of(invocation, model, ct) is not { Name: "DisableAntiforgery" } call)
        {
            return null;
        }

        if (call.ContainingType is { IsResolved: true } resolved
            && resolved.Namespace?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) != true)
        {
            return null;
        }

        if (invocation.Expression is not MemberAccessExpressionSyntax || StartsFromMapGet(invocation))
        {
            return null;
        }

        return new RuleMatch(
            invocation,
            "DisableAntiforgery turns off CSRF protection for this endpoint (CWE-352). Keep antiforgery enabled unless the endpoint never accepts cookie authentication or verifies a request signature.",
            Severity.Medium);
    }

    private static bool StartsFromMapGet(ExpressionSyntax expression)
    {
        var current = expression;
        while (current is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access })
        {
            if (access.Name.Identifier.ValueText is "MapGet")
            {
                return true;
            }

            current = access.Expression;
        }

        return false;
    }
}
