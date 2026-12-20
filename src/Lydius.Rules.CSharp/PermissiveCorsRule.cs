using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overly permissive cross-origin resource sharing (CWE-284):
/// <list type="bullet">
/// <item><c>CorsPolicyBuilder.SetIsOriginAllowed</c> with a callback that accepts every origin, or
/// <c>AllowAnyOrigin()</c> / <c>[EnableCors("*")]</c> combined with <c>AllowCredentials()</c> (High);</item>
/// <item><c>AllowAnyOrigin()</c>, <c>SetIsOriginAllowed(_ =&gt; true)</c> or <c>[EnableCors("*")]</c> without
/// credentials (Medium).</item>
/// </list>
/// </summary>
[LydiusRule(
    "csharp/permissive-cors",
    FindingKind.Sast,
    "Permissive CORS policy",
    Severity.High,
    "CorsPolicyBuilder.SetIsOriginAllowed accepting all origins, and AllowAnyOrigin() or [EnableCors(\"*\")] (High with credentials, Medium without).",
    HelpUri = "https://cwe.mitre.org/data/definitions/284.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PermissiveCorsRule : ICSharpRule
{
    private const string CorsPolicyBuilder = "Microsoft.AspNetCore.Cors.Infrastructure.CorsPolicyBuilder";
    private const string EnableCorsAttribute = "System.Web.Http.Cors.EnableCorsAttribute";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            var match = node switch
            {
                InvocationExpressionSyntax invocation => CheckInvocation(invocation, model, ct),
                AttributeSyntax attribute => CheckAttribute(attribute, model, ct),
                _ => null,
            };

            if (match is not null)
            {
                yield return match;
            }
        }
    }

    private static RuleMatch? CheckInvocation(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call
            || invocation.Expression is not MemberAccessExpressionSyntax)
        {
            return null;
        }

        if (call.Name == "AllowAnyOrigin" && invocation.ArgumentList.Arguments.Count == 0 && IsCorsBuilder(call))
        {
            var withCredentials = HasAllowCredentialsInScope(invocation);
            return withCredentials
                ? new RuleMatch(
                    invocation,
                    "AllowAnyOrigin combined with AllowCredentials exposes authenticated responses to every website (CWE-284). Restrict allowed origins with WithOrigins.")
                : new RuleMatch(
                    invocation,
                    "AllowAnyOrigin lets any website read cross-origin responses from this application (CWE-284). Restrict allowed origins with WithOrigins unless this is an intentionally public API.",
                    Severity.Medium);
        }

        if (call.Name == "SetIsOriginAllowed" && invocation.ArgumentList.Arguments is [var predicate]
            && IsCorsBuilder(call)
            && TlsValidationRule.AcceptsAll(predicate.Expression, model, ct))
        {
            var withCredentials = HasAllowCredentialsInScope(invocation);
            return withCredentials
                ? new RuleMatch(
                    invocation,
                    "SetIsOriginAllowed accepts every origin while AllowCredentials is enabled, reflecting any Origin header so untrusted sites can read authenticated responses (CWE-284). Validate the origin against an explicit allowlist.")
                : new RuleMatch(
                    invocation,
                    "SetIsOriginAllowed returns true for every origin, allowing any website to read cross-origin responses (CWE-284). Validate the origin or list trusted origins with WithOrigins.",
                    Severity.Medium);
        }

        return null;
    }

    private static RuleMatch? CheckAttribute(AttributeSyntax attribute, SemanticModel model, CancellationToken ct)
    {
        if (TypeRef.FromSyntax(attribute.Name)?.Name is not ("EnableCors" or "EnableCorsAttribute")
            || attribute.ArgumentList is null)
        {
            return null;
        }

        var resolved = TypeRef.From(model.GetTypeInfo(attribute, ct).Type);
        if (resolved is { IsResolved: true } r && !r.Is(EnableCorsAttribute))
        {
            return null;
        }

        var originsArg = attribute.ArgumentList.Arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == "origins")
            ?? attribute.ArgumentList.Arguments.FirstOrDefault(a => a.NameColon is null && a.NameEquals is null);
        if (originsArg is null
            || model.GetConstantValue(originsArg.Expression, ct) is not { HasValue: true, Value: "*" })
        {
            return null;
        }

        var supportsCredentials = attribute.ArgumentList.Arguments.Any(a =>
            a.NameEquals?.Name.Identifier.ValueText == "SupportsCredentials"
            && (model.GetConstantValue(a.Expression, ct) is { HasValue: true, Value: true }
                || a.Expression.IsKind(SyntaxKind.TrueLiteralExpression)));

        return supportsCredentials
            ? new RuleMatch(
                attribute,
                "[EnableCors(\"*\")] with SupportsCredentials = true exposes authenticated responses to every website (CWE-284). Specify explicit trusted origins.")
            : new RuleMatch(
                attribute,
                "[EnableCors(\"*\")] allows any website to read cross-origin responses (CWE-284). Specify explicit trusted origins unless this is a public API.",
                Severity.Medium);
    }

    private static bool IsCorsBuilder(CallTarget call) =>
        call.ContainingType is not { IsResolved: true } resolved || resolved.Is(CorsPolicyBuilder);

    private static bool HasAllowCredentialsInScope(InvocationExpressionSyntax invocation)
    {
        var scope = invocation.FirstAncestorOrSelf<SyntaxNode>(
            n => n is AnonymousFunctionExpressionSyntax or BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax)
            ?? invocation.RootChain();
        return scope.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i =>
            i.ArgumentList.Arguments.Count == 0
            && i.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "AllowCredentials" });
    }
}

file static class SyntaxChainExtensions
{
    public static SyntaxNode RootChain(this SyntaxNode node)
    {
        var current = node;
        while (current.Parent is MemberAccessExpressionSyntax or InvocationExpressionSyntax)
        {
            current = current.Parent;
        }

        return current;
    }
}
