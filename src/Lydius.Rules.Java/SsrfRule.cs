using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Server-side request forgery (CWE-918): outbound HTTP requests whose URL comes from request data (see
/// <see cref="RequestData"/>), so a caller can make the server reach internal services or cloud metadata endpoints.
/// Clients: <c>URL.openConnection</c>/<c>openStream</c>, <c>java.net.http.HttpRequest</c>, Spring's
/// <c>RestTemplate</c>, <c>WebClient</c> and <c>RestClient</c>, Apache HttpClient's <c>HttpGet</c>…, OkHttp's
/// <c>Request.Builder</c> and Jsoup's <c>connect</c>. Not reported: a URL that starts with a fixed host and path
/// (<c>"https://api.example.com/users/" + id</c>, or a URI template such as <c>uri("/users/{id}", id)</c>), and methods
/// that check the URL or its host first.
/// </summary>
[LydiusRule(
    "java/ssrf",
    FindingKind.Sast,
    "Server-side request forgery",
    Severity.High,
    "URL connections, java.net.http, RestTemplate, WebClient, RestClient, Apache HttpClient, OkHttp and Jsoup requests whose URL comes from request data without a host check.",
    HelpUri = "https://cwe.mitre.org/data/definitions/918.html",
    Group = "Injection")]
public sealed class SsrfRule : IJavaRule
{
    private static readonly HashSet<string> ApacheRequests = new(StringComparer.Ordinal)
    {
        "HttpGet", "HttpPost", "HttpPut", "HttpDelete", "HttpPatch", "HttpHead", "HttpOptions",
    };

    private static readonly string[] ApachePackages = ["org.apache.http.client.methods", "org.apache.hc.client5.http.classic.methods"];

    private static readonly HashSet<string> RestTemplateMethods = new(StringComparer.Ordinal)
    {
        "getForObject", "getForEntity", "postForObject", "postForEntity", "postForLocation", "put", "patchForObject",
        "delete", "exchange", "execute", "headForHeaders", "optionsForAllow",
    };

    private static readonly string[] RestTemplates = ["org.springframework.web.client.RestTemplate", "org.springframework.web.client.RestOperations"];

    private static readonly string[] FluentClients =
    [
        "org.springframework.web.reactive.function.client.WebClient", "org.springframework.web.client.RestClient", "java.net.http.HttpRequest",
    ];

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (Request(tree, node) is not var (client, url)
                || !RequestData.Contains(url) || Urls.FixesTarget(Urls.ConstantPrefix(url)) || Urls.IsChecked(node, url))
            {
                continue;
            }

            yield return new JavaRuleMatch(
                node,
                $"The URL given to {client} comes from the request, so a caller can make this server reach internal services or the cloud metadata endpoint (CWE-918). Use a fixed base URL, or check the host against an allowlist first.");
        }
    }

    /// <summary>The HTTP client the node sends a request with, and the expression holding the URL.</summary>
    private static (string Client, JavaNode Url)? Request(JavaSyntaxTree tree, JavaNode node)
    {
        if (node.Kind == "object_creation_expression")
        {
            return ApacheRequest(tree, node);
        }

        if (JavaSyntaxTree.MethodName(node) is not { } method || JavaSyntaxTree.Receiver(node) is not { } receiver)
        {
            return null;
        }

        if (method is "openConnection" or "openStream" or "getContent")
        {
            return IsUrl(tree, receiver) ? ($"URL.{method}", receiver) : null;
        }

        return JavaSyntaxTree.Arguments(node) is [var url, ..] ? CallRequest(tree, method, receiver, url) : null;
    }

    /// <summary>The client a call taking the URL as its first argument sends a request with.</summary>
    private static (string Client, JavaNode Url)? CallRequest(JavaSyntaxTree tree, string method, JavaNode receiver, JavaNode url) =>
        method switch
        {
            "connect" when tree.IsType(receiver, "org.jsoup.Jsoup") => ("Jsoup.connect", url),
            "newBuilder" when tree.IsType(receiver, "java.net.http.HttpRequest") => ("HttpRequest.newBuilder", url),
            "create" when tree.IsAnyType(receiver, FluentClients) => ($"{receiver.Text}.create", url),
            _ when RestTemplateMethods.Contains(method) && tree.IsAnyType(Code.DeclaredType(receiver), RestTemplates) => ($"RestTemplate.{method}", url),
            "uri" or "baseUrl" when FluentClient(tree, receiver) is { } client => ($"{client}.{method}", url),
            "url" when IsOkHttpBuilder(tree, receiver) => ("Request.Builder.url", url),
            _ => null,
        };

    private static (string Client, JavaNode Url)? ApacheRequest(JavaSyntaxTree tree, JavaNode creation)
    {
        var type = creation.Field("type");
        if (type is null || JavaSyntaxTree.TypeName(type)?.Split('.')[^1] is not { } name || !ApacheRequests.Contains(name)
            || !ApachePackages.Any(package => tree.IsType(type, $"{package}.{name}")))
        {
            return null;
        }

        return JavaSyntaxTree.Arguments(creation) is [var url, ..] ? ($"new {name}", url) : null;
    }

    private static bool IsUrl(JavaSyntaxTree tree, JavaNode receiver)
    {
        receiver = JavaSyntaxTree.Unwrap(receiver);
        return receiver.Kind switch
        {
            "object_creation_expression" => tree.IsType(receiver.Field("type"), "java.net.URL"),
            "identifier" => tree.IsType(Code.DeclaredType(receiver), "java.net.URL"),
            "method_invocation" => JavaSyntaxTree.MethodName(receiver) == "toURL",
            _ => false,
        };
    }

    /// <summary>
    /// The client a call chain starts from (<c>WebClient</c>, <c>RestClient</c> or <c>HttpRequest</c>, the class or a
    /// variable of it), by its simple name; null for any other chain.
    /// </summary>
    private static string? FluentClient(JavaSyntaxTree tree, JavaNode receiver)
    {
        if (ChainRoot(receiver) is not { } root)
        {
            return null;
        }

        var type = root.Kind == "identifier" && !tree.IsAnyType(root, FluentClients) ? Code.DeclaredType(root) : root;
        return FluentClients.FirstOrDefault(client => tree.IsType(type, client))?.Split('.')[^1];
    }

    /// <summary>A call chain started from <c>new Request.Builder()</c> of OkHttp.</summary>
    private static bool IsOkHttpBuilder(JavaSyntaxTree tree, JavaNode receiver) =>
        ChainRoot(receiver) is { Kind: "object_creation_expression" } creation && creation.Field("type") is { } type
            && JavaSyntaxTree.TypeName(type) is "Request.Builder" or "okhttp3.Request.Builder"
            && (JavaSyntaxTree.TypeName(type) == "okhttp3.Request.Builder" || tree.TypeImports.GetValueOrDefault("Request") == "okhttp3.Request" || tree.WildcardImports.Contains("okhttp3"));

    /// <summary>The expression a call chain starts from: <c>client</c> in <c>client.get().uri(u)</c>; null for an unqualified call.</summary>
    private static JavaNode? ChainRoot(JavaNode receiver)
    {
        var current = JavaSyntaxTree.Unwrap(receiver);
        while (current.Kind == "method_invocation")
        {
            if (JavaSyntaxTree.Receiver(current) is not { } next)
            {
                return null;
            }

            current = JavaSyntaxTree.Unwrap(next);
        }

        return current.Kind is "identifier" or "object_creation_expression" ? current : null;
    }
}
