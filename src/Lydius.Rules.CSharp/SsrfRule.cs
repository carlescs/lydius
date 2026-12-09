using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Server-side request forgery (CWE-918): inside an HTTP handler, outbound <c>HttpClient</c> or
/// <c>HttpRequestMessage</c> requests whose URL or target host comes from caller input without a host
/// allowlist check (High), or whose fixed-host URL embeds unescaped caller strings in the path or query (Medium).
/// </summary>
[LydiusRule(
    "csharp/ssrf",
    FindingKind.Sast,
    "Server-side request forgery",
    Severity.High,
    "Outbound HttpClient or HttpRequestMessage calls in HTTP handlers whose URL or host comes from caller input without a host allowlist check, or with unescaped path/query segments (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/918.html",
    Group = "Injection")]
public sealed class SsrfRule : ICSharpRule
{
    private const string HttpClient = "System.Net.Http.HttpClient";
    private const string HttpRequestMessage = "System.Net.Http.HttpRequestMessage";
    private const string HttpClientJsonExtensions = "System.Net.Http.Json.HttpClientJsonExtensions";

    private static readonly HashSet<string> ClientMethods = new(StringComparer.Ordinal)
    {
        "GetAsync", "GetStringAsync", "GetByteArrayAsync", "GetStreamAsync",
        "PostAsync", "PutAsync", "PatchAsync", "DeleteAsync",
    };

    private static readonly HashSet<string> JsonExtensionMethods = new(StringComparer.Ordinal)
    {
        "GetFromJsonAsync", "PostAsJsonAsync", "PutAsJsonAsync", "PatchAsJsonAsync", "DeleteFromJsonAsync",
    };

    private static readonly string[] UrlEncoders =
    [
        "System.Uri",
        "System.Net.WebUtility",
        "System.Web.HttpUtility",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            var target = node switch
            {
                InvocationExpressionSyntax invocation => ClientCall(invocation, model, ct),
                BaseObjectCreationExpressionSyntax creation => RequestMessageCreation(creation, model, ct),
                AssignmentExpressionSyntax => RequestUriAssignment(node, model, ct),
                _ => null,
            };

            if (target is not var (sinkName, urlExpr)
                || !WebEndpoint.IsHttpHandler(node, model, ct)
                || HasHostAllowlistCheck(node))
            {
                continue;
            }

            switch (ClassifyUrl(urlExpr, model, ct))
            {
                case UrlRisk.ControlledHost:
                    yield return new RuleMatch(
                        node,
                        $"Outbound request in {sinkName} uses a URL or host controlled by the caller, allowing server-side request forgery against internal services (CWE-918). Use a fixed base URL or validate Uri.Host against an allowlist.");
                    break;

                case UrlRisk.UnescapedPathOrQuery:
                    yield return new RuleMatch(
                        node,
                        $"Outbound request URL in {sinkName} interpolates or concatenates unescaped request input into the path or query, allowing path traversal or parameter injection on the upstream service (CWE-918). Encode each segment with Uri.EscapeDataString.",
                        Severity.Medium);
                    break;
            }
        }
    }

    private enum UrlRisk
    {
        None,
        UnescapedPathOrQuery,
        ControlledHost,
    }

    private static (string Sink, ExpressionSyntax Url)? ClientCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call)
        {
            return null;
        }

        if (ClientMethods.Contains(call.Name)
            && (call.ContainingType is { IsResolved: true } hc ? hc.Is(HttpClient) : call.ReceiverTypes.Any(r => r.Name == "HttpClient")))
        {
            var arg = call.Argument(invocation.ArgumentList, "requestUri", 0);
            return arg is null ? null : ($"HttpClient.{call.Name}", arg.Expression);
        }

        if (JsonExtensionMethods.Contains(call.Name)
            && (call.ContainingType is not { IsResolved: true } jsonType || jsonType.Is(HttpClientJsonExtensions)))
        {
            var isStatic = invocation.Expression is MemberAccessExpressionSyntax { Expression: var r }
                && TypeRef.FromSyntax(r) is { Name: "HttpClientJsonExtensions" };
            var arg = call.Argument(invocation.ArgumentList, "requestUri", isStatic ? 1 : 0);
            return arg is null ? null : ($"HttpClient.{call.Name}", arg.Expression);
        }

        return null;
    }

    private static (string Sink, ExpressionSyntax Url)? RequestMessageCreation(
        BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        if (creation.ArgumentList is not { Arguments.Count: >= 2 } list)
        {
            return null;
        }

        var type = model.GetTypeInfo(creation, ct).Type;
        var typeRef = TypeRef.From(type) ?? (creation is ObjectCreationExpressionSyntax o ? TypeRef.FromSyntax(o.Type) : null);
        if (typeRef is not { } t || !t.Is(HttpRequestMessage))
        {
            return null;
        }

        var ctor = model.GetSymbolInfo(creation, ct).Symbol as IMethodSymbol;
        var uriArg = CallTarget.FindArgument(list, ctor, "requestUri", 1);
        return uriArg is null ? null : ("new HttpRequestMessage", uriArg.Expression);
    }

    private static (string Sink, ExpressionSyntax Url)? RequestUriAssignment(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (MemberAssignment.Of(node, model, ct) is not { Name: "RequestUri" } assignment
            || !assignment.IsOn(HttpRequestMessage))
        {
            return null;
        }

        return ("HttpRequestMessage.RequestUri", assignment.Value);
    }

    private static UrlRisk ClassifyUrl(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4 || model.GetConstantValue(expression, ct).HasValue)
        {
            return UrlRisk.None;
        }

        expression = Unwrap(expression);
        if (UriCreation(expression, model, ct) is { } uriCreation)
        {
            return ClassifyUriCreation(uriCreation, model, depth, ct);
        }

        if (expression is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local)
        {
            var risks = StringFlow.Assignments(local, id, model, ct).Select(v => ClassifyUrl(v, model, ct, depth + 1)).ToList();
            return risks.Count == 0 ? UrlRisk.None : risks.Max();
        }

        if (WebEndpoint.IsUntrustedInput(expression, model, ct, depth))
        {
            return UrlRisk.ControlledHost;
        }

        if (!ContainsUnescapedUntrusted(expression, model, ct, depth))
        {
            return UrlRisk.None;
        }

        return StartsWithFixedHostOrRelativePath(expression, model, ct)
            ? UrlRisk.UnescapedPathOrQuery
            : UrlRisk.ControlledHost;
    }

    /// <summary>The expression inside parentheses and casts.</summary>
    private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax p:
                    expression = p.Expression;
                    break;
                case CastExpressionSyntax c:
                    expression = c.Expression;
                    break;
                default:
                    return expression;
            }
        }
    }

    /// <summary><c>new Uri(…)</c> with at least one argument.</summary>
    private static BaseObjectCreationExpressionSyntax? UriCreation(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (expression is not BaseObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: > 0 } creation)
        {
            return null;
        }

        var type = TypeRef.From(model.GetTypeInfo(creation, ct).Type) ?? (creation is ObjectCreationExpressionSyntax oc ? TypeRef.FromSyntax(oc.Type) : null);
        return type is { } t && t.Is("System.Uri") ? creation : null;
    }

    /// <summary><c>new Uri(inner)</c>, <c>new Uri(inner, UriKind.Relative)</c> or <c>new Uri(baseUri, relative)</c>.</summary>
    private static UrlRisk ClassifyUriCreation(BaseObjectCreationExpressionSyntax creation, SemanticModel model, int depth, CancellationToken ct)
    {
        var arguments = creation.ArgumentList!.Arguments;
        var first = arguments[0].Expression;
        var isRelative = arguments.Skip(1).Any(a => a.Expression.ToString().EndsWith("Relative", StringComparison.Ordinal));
        if (isRelative)
        {
            return ContainsUnescapedUntrusted(first, model, ct, depth + 1) ? UrlRisk.UnescapedPathOrQuery : UrlRisk.None;
        }

        // new Uri(baseUri, relative) with a non-untrusted baseUri fixes the host.
        if (arguments.Count >= 2
            && !WebEndpoint.ContainsUntrustedInput(first, model, ct)
            && !arguments[1].Expression.ToString().Contains("UriKind", StringComparison.Ordinal))
        {
            return ContainsUnescapedUntrusted(arguments[1].Expression, model, ct, depth + 1) ? UrlRisk.UnescapedPathOrQuery : UrlRisk.None;
        }

        return ClassifyUrl(first, model, ct, depth + 1);
    }

    private static bool StartsWithFixedHostOrRelativePath(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        var prefix = LeadingConstantPrefix(expression, model, ct);
        if (prefix is null)
        {
            return false;
        }

        if (prefix.StartsWith('/') && !prefix.StartsWith("//", StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var scheme in (ReadOnlySpan<string>)["https://", "http://"])
        {
            if (prefix.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            {
                var afterScheme = prefix[scheme.Length..];
                var slash = afterScheme.IndexOf('/');
                return slash > 0;
            }
        }

        return false;
    }

    /// <summary>The constant text a string built at run time starts with: <c>"/items/"</c> in <c>$"/items/{id}"</c>.</summary>
    internal static string? LeadingConstantPrefix(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) => expression switch
    {
        InterpolatedStringExpressionSyntax { Contents: [InterpolatedStringTextSyntax firstText, ..] } => firstText.TextToken.ValueText,
        BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression, Left: var left }
            when model.GetConstantValue(left, ct) is { HasValue: true, Value: string s } => s,
        BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression, Left: var left } => LeadingConstantPrefix(left, model, ct),
        InvocationExpressionSyntax invocation when CallTarget.Of(invocation, model, ct) is { Name: "Format", ContainingType: { } t } && t.Is("System.String")
            && invocation.ArgumentList.Arguments is [var fmt, ..]
            && model.GetConstantValue(fmt.Expression, ct) is { HasValue: true, Value: string formatStr } =>
            formatStr.IndexOf('{') is >= 0 and var brace ? formatStr[..brace] : formatStr,
        _ => null,
    };

    private static bool ContainsUnescapedUntrusted(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 4 || model.GetConstantValue(expression, ct).HasValue || IsUrlEncoded(expression, model, ct))
        {
            return false;
        }

        switch (expression)
        {
            case ParenthesizedExpressionSyntax p:
                return ContainsUnescapedUntrusted(p.Expression, model, ct, depth);

            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression):
                return ContainsUnescapedUntrusted(binary.Left, model, ct, depth + 1)
                    || ContainsUnescapedUntrusted(binary.Right, model, ct, depth + 1);

            case InterpolatedStringExpressionSyntax interpolated:
                return interpolated.Contents.OfType<InterpolationSyntax>()
                    .Any(i => ContainsUnescapedUntrusted(i.Expression, model, ct, depth + 1));

            case InvocationExpressionSyntax invocation when CallTarget.Of(invocation, model, ct) is { } call && StringParts(call, invocation) is { } args:
                return args.Any(a => ContainsUnescapedUntrusted(a.Expression, model, ct, depth + 1));

            case IdentifierNameSyntax id when model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local:
                return StringFlow.Assignments(local, id, model, ct)
                    .Any(v => ContainsUnescapedUntrusted(v, model, ct, depth + 1));

            default:
                return WebEndpoint.IsUntrustedInput(expression, model, ct, depth);
        }
    }

    /// <summary>The arguments <c>string.Concat</c>, <c>string.Join</c> and <c>string.Format</c> (after the format) put in their result; null for other calls.</summary>
    private static IEnumerable<ArgumentSyntax>? StringParts(CallTarget call, InvocationExpressionSyntax invocation)
    {
        if (call.ContainingType is not { } type || !type.Is("System.String") || call.Name is not ("Format" or "Concat" or "Join"))
        {
            return null;
        }

        var arguments = invocation.ArgumentList.Arguments;
        return call.Name == "Format" ? arguments.Skip(1) : arguments;
    }

    private static bool IsUrlEncoded(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        expression is InvocationExpressionSyntax invocation
        && CallTarget.Of(invocation, model, ct) is { Name: "EscapeDataString" or "UrlEncode" } call
        && (call.ContainingType is not { IsResolved: true } t || t.IsAny(UrlEncoders));

    /// <summary>True when the enclosing handler checks <c>.Host</c>, <c>.Authority</c> or <c>.DnsSafeHost</c> before sending.</summary>
    private static bool HasHostAllowlistCheck(SyntaxNode sink)
    {
        var scope = sink.FirstAncestorOrSelf<SyntaxNode>(
            n => n is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax);
        if (scope is null)
        {
            return false;
        }

        return scope.DescendantNodes().Any(n =>
            n.SpanStart < sink.SpanStart
            && n is IfStatementSyntax or SwitchStatementSyntax or ConditionalExpressionSyntax
            && n.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
                .Any(m => m.Name.Identifier.ValueText is "Host" or "Authority" or "DnsSafeHost"));
    }
}
