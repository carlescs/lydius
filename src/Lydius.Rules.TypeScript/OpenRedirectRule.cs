using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Open redirects (CWE-601): a redirect whose target comes from the request (see <see cref="RequestData"/>), so a link
/// to this site can send users on to a phishing page. Sinks: <c>res.redirect</c> (Express, Fastify's
/// <c>reply.redirect</c>, Koa's <c>ctx.redirect</c>), <c>res.location</c>, and a <c>Location</c> header set with
/// <c>setHeader</c>, <c>set</c>, <c>header</c> or <c>writeHead</c>. Not reported: a target that starts with a fixed
/// path or host (<c>`/orders/${id}`</c>), and functions that check the URL first (<c>startsWith</c>, <c>new URL(…)</c>
/// with a <c>host</c>, <c>hostname</c> or <c>origin</c> test, or an allowlist's <c>includes</c>/<c>has</c>).
/// </summary>
[LydiusRule(
    "typescript/open-redirect",
    FindingKind.Sast,
    "Open redirect",
    Severity.Medium,
    "res.redirect, res.location and Location headers whose URL comes from request data without a check.",
    HelpUri = "https://cwe.mitre.org/data/definitions/601.html",
    Group = "Injection")]
public sealed class OpenRedirectRule : ITypeScriptRule
{
    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            ct.ThrowIfCancellationRequested();
            if (Target(call) is not var (sink, url) || !RequestData.Contains(url) || Urls.FixesTarget(Urls.ConstantPrefix(url))
                || Urls.IsChecked(call, url))
            {
                continue;
            }

            yield return new TsRuleMatch(
                call,
                $"{sink} sends the user to a URL taken from the request, so a link to this site can forward them to any other site (CWE-601). Redirect only to relative paths you check (starting with a single '/'), or to hosts on an allowlist.");
        }
    }

    private static (string Sink, TsNode Url)? Target(TsNode call)
    {
        if (Calls.Receiver(call) is null || Calls.CalleeName(call) is not { } name)
        {
            return null;
        }

        var arguments = StringFlow.Arguments(call);
        switch (name)
        {
            // res.redirect(url), res.redirect(301, url), reply.redirect(url, 301)
            case "redirect" when arguments.Count > 0:
                return ("redirect", arguments.FirstOrDefault(a => TsSyntaxTree.Unwrap(a).Kind != "number") ?? arguments[0]);
            case "location" when arguments.Count == 1:
                return ("location", arguments[0]);
            case "setHeader" or "set" or "header" or "setHeaders" when arguments.Count >= 2 && IsLocation(arguments[0]):
                return ($"{name}('Location')", arguments[1]);
            case "writeHead" or "set" or "header" when arguments.FirstOrDefault(a => a.Kind == "object") is { } headers
                && LocationValue(headers) is { } value:
                return ($"{name} with a Location header", value);
            default:
                return null;
        }
    }

    private static bool IsLocation(TsNode node) =>
        string.Equals(TsSyntaxTree.StringValue(node), "location", StringComparison.OrdinalIgnoreCase);

    private static TsNode? LocationValue(TsNode headers) => headers.NamedChildren
        .Where(p => p.Kind == "pair" && p.Field("key") is { } key && string.Equals(Calls.Name(key), "location", StringComparison.OrdinalIgnoreCase))
        .Select(p => p.Field("value")).FirstOrDefault();
}
