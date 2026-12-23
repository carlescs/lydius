using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Open redirects (CWE-601): inside an HTTP handler, a redirect whose target comes from the request
/// (<c>returnUrl</c>, <c>Request.Query["next"]</c>), so a link to this site can send users on to a phishing page.
/// Sinks: the controller and page model <c>Redirect*</c> methods, <c>Results.Redirect</c> and
/// <c>TypedResults.Redirect</c>, <c>HttpResponse.Redirect</c> and <c>new RedirectResult(…)</c>. Not reported: a target
/// that starts with a fixed path (<c>"/orders/" + id</c>) or a fixed host, <c>LocalRedirect</c>, and handlers that
/// check the URL with <c>IsLocalUrl</c> or compare its <c>Host</c>.
/// </summary>
[LydiusRule(
    "csharp/open-redirect",
    FindingKind.Sast,
    "Open redirect",
    Severity.Medium,
    "Redirect, Results.Redirect, Response.Redirect and RedirectResult targets taken from request input without an IsLocalUrl or host check.",
    HelpUri = "https://cwe.mitre.org/data/definitions/601.html",
    Group = "Injection")]
public sealed class OpenRedirectRule : ICSharpRule
{
    private static readonly HashSet<string> RedirectMethods = new(StringComparer.Ordinal)
    {
        "Redirect", "RedirectPermanent", "RedirectPreserveMethod", "RedirectPermanentPreserveMethod",
    };

    private static readonly HashSet<string> RedirectOwners = new(StringComparer.Ordinal)
    {
        "ControllerBase", "Controller", "PageModel", "Results", "TypedResults", "HttpResponse",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            var target = node switch
            {
                InvocationExpressionSyntax invocation => RedirectCall(invocation, model, ct),
                BaseObjectCreationExpressionSyntax creation => RedirectResultCreation(creation, model, ct),
                _ => null,
            };
            if (target is not var (sink, url) || WebEndpoint.FindHandler(node, model, ct) is not { } handler
                || !IsUserControlled(url, model, ct) || IsChecked(handler, node))
            {
                continue;
            }

            yield return new RuleMatch(
                node,
                $"{sink} sends the user to a URL taken from the request, so a link to this site can forward them to any other site (CWE-601). Use LocalRedirect, or check the URL with Url.IsLocalUrl first.");
        }
    }

    private static (string Sink, ExpressionSyntax Url)? RedirectCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call || !RedirectMethods.Contains(call.Name)
            || invocation.ArgumentList.Arguments.Count == 0)
        {
            return null;
        }

        // Redirect(url) inside a controller has no receiver: the method is the controller's own. Response.Redirect(url)
        // names the property when ASP.NET Core is not resolved.
        var owner = invocation.Expression switch
        {
            IdentifierNameSyntax => call.ContainingType ?? OwnType(invocation, model, ct),
            MemberAccessExpressionSyntax { Expression: var receiver } when MemberAssignment.NameOf(receiver) == "Response"
                && call.ContainingType is not { IsResolved: true } => new TypeRef(null, "HttpResponse"),
            _ => call.ContainingType,
        };
        if (owner is not { } type || !RedirectOwners.Contains(type.Name) && !call.ReceiverTypes.Any(r => RedirectOwners.Contains(r.Name)))
        {
            return null;
        }

        var argument = call.Argument(invocation.ArgumentList, "url", 0) ?? call.Argument(invocation.ArgumentList, "location", 0);
        return argument is null ? null : ($"{type.Name}.{call.Name}", argument.Expression);
    }

    /// <summary>The base class of the class around an unqualified call, for <c>Redirect(url)</c> in a controller.</summary>
    private static TypeRef? OwnType(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (node.FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { } type)
        {
            return null;
        }

        return TypeRef.SelfAndBases(model.GetDeclaredSymbol(type, ct) as ITypeSymbol).FirstOrDefault(t => RedirectOwners.Contains(t.Name)) is { Name: not null } found
            ? found
            : type.BaseList?.Types.Select(b => TypeRef.FromSyntax(b.Type)).OfType<TypeRef>().FirstOrDefault(t => RedirectOwners.Contains(t.Name));
    }

    private static (string Sink, ExpressionSyntax Url)? RedirectResultCreation(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        var type = TypeRef.From(model.GetTypeInfo(creation, ct).Type) ?? (creation is ObjectCreationExpressionSyntax o ? TypeRef.FromSyntax(o.Type) : null);
        return type is { Name: "RedirectResult" } && creation.ArgumentList?.Arguments is [var url, ..]
            ? ("new RedirectResult", url.Expression)
            : null;
    }

    /// <summary>
    /// Request input as a whole, or built into a string that does not start with a fixed path or host. A path prefix
    /// must hold more than the leading slash: <c>"/" + next</c> becomes <c>//evil.example</c>.
    /// </summary>
    private static bool IsUserControlled(ExpressionSyntax url, SemanticModel model, CancellationToken ct)
    {
        if (WebEndpoint.IsUntrustedInput(url, model, ct))
        {
            return true;
        }

        if (!WebEndpoint.ContainsUntrustedInput(url, model, ct))
        {
            return false;
        }

        return SsrfRule.LeadingConstantPrefix(url, model, ct) is not { } prefix || !IsFixed(prefix);
    }

    private static bool IsFixed(string prefix)
    {
        if (prefix.Length >= 2 && prefix[0] == '/' && prefix[1] is not ('/' or '\\'))
        {
            return true;
        }

        foreach (var scheme in (ReadOnlySpan<string>)["https://", "http://"])
        {
            if (prefix.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            {
                return prefix[scheme.Length..].IndexOf('/') >= 1; // after a host of at least one character
            }
        }

        return false;
    }

    /// <summary>A call to <c>IsLocalUrl</c>, or a test of a <c>Host</c>, in the handler before the redirect.</summary>
    private static bool IsChecked(SyntaxNode handler, SyntaxNode sink) =>
        handler.DescendantNodes().Any(n => n.SpanStart < sink.SpanStart && n switch
        {
            InvocationExpressionSyntax invocation => MemberAssignment.NameOf(invocation.Expression) is "IsLocalUrl" or "IsLocalPath",
            MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Host" or "Authority" or "IsAbsoluteUri" } access =>
                access.Ancestors().Any(a => a is IfStatementSyntax or ConditionalExpressionSyntax or SwitchStatementSyntax or BinaryExpressionSyntax),
            _ => false,
        });
}
