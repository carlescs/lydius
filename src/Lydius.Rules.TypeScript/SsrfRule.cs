using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Server-side request forgery (CWE-918): outbound HTTP requests whose URL comes from request data (see
/// <see cref="RequestData"/>), so a caller can make the server reach internal services or cloud metadata endpoints.
/// Clients: <c>fetch</c> (global, <c>node-fetch</c>, <c>undici</c>), <c>axios</c> (also with a <c>url</c> or
/// <c>baseURL</c> option), <c>got</c>, <c>superagent</c>, <c>needle</c> and Node's <c>http</c>/<c>https</c>
/// <c>get</c> and <c>request</c>. Not reported: a URL that starts with a fixed host and path
/// (<c>`https://api.example.com/users/${id}`</c>), and functions that check the URL or its host first.
/// </summary>
[LydiusRule(
    "typescript/ssrf",
    FindingKind.Sast,
    "Server-side request forgery",
    Severity.High,
    "fetch, axios, got, superagent, needle and http(s) requests whose URL comes from request data without a host check.",
    HelpUri = "https://cwe.mitre.org/data/definitions/918.html",
    Group = "Injection")]
public sealed class SsrfRule : ITypeScriptRule
{
    private static readonly HashSet<string> ClientModules = new(StringComparer.Ordinal)
    {
        "axios", "got", "node-fetch", "undici", "superagent", "needle", "cross-fetch", "isomorphic-fetch",
    };

    private static readonly HashSet<string> NodeModules = new(StringComparer.Ordinal) { "http", "https" };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            ct.ThrowIfCancellationRequested();
            if (Client(tree, call) is not { } client || StringFlow.Arguments(call) is not [var first, ..])
            {
                continue;
            }

            var url = TsSyntaxTree.Unwrap(first) is { Kind: "object" } config ? Option(config, "url") ?? Option(config, "baseURL") : first;
            if (url is null || !RequestData.Contains(url) || Urls.FixesTarget(Urls.ConstantPrefix(url)) || Urls.IsChecked(call, url))
            {
                continue;
            }

            yield return new TsRuleMatch(
                call,
                $"The URL passed to {client} comes from the request, so a caller can make this server reach internal services or the cloud metadata endpoint (CWE-918). Use a fixed base URL, or check the host against an allowlist first.");
        }
    }

    private static string? Client(TsSyntaxTree tree, TsNode call)
    {
        if (call.Field("function") is not { } callee)
        {
            return null;
        }

        if (tree.Resolve(callee) is { } target)
        {
            if (ClientModules.Contains(target.Module))
            {
                return target.Name is ImportedName.Default or ImportedName.Namespace ? target.Module : $"{target.Module}.{target.Name}";
            }

            return NodeModules.Contains(target.Module) && target.Name is "get" or "request" ? $"{target.Module}.{target.Name}" : null;
        }

        // The global fetch, when nothing imports another.
        return TsSyntaxTree.Unwrap(callee) is { Kind: "identifier", Text: "fetch" } ? "fetch" : null;
    }

    private static TsNode? Option(TsNode config, string name) => config.NamedChildren
        .Where(p => p.Kind == "pair" && p.Field("key") is { } key && Calls.Name(key) == name)
        .Select(p => p.Field("value")).FirstOrDefault();
}
