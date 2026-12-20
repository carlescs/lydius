using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Stylesheets that load other files over plain HTTP: <c>@import</c> of an <c>http://</c> stylesheet is Medium (CSS can
/// hide, move and restyle anything on the page, and read attribute values out through selectors), while <c>url()</c>
/// images and fonts are Low. URLs to this machine (<c>localhost</c>, <c>127.0.0.1</c>) are not reported.
/// </summary>
[LydiusRule(
    "css/cleartext-url",
    FindingKind.Sast,
    "Stylesheet resource loaded over HTTP",
    Severity.Medium,
    "@import and url() pointing to plain http:// URLs.",
    HelpUri = "https://cwe.mitre.org/data/definitions/319.html",
    Group = "Security",
    IsSecurityHotspot = true)]
public sealed class CssCleartextUrlRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            var url = node.Kind switch
            {
                "call_expression" when IsUrlFunction(node) => node.NamedChildren.FirstOrDefault(c => c.Kind == "arguments")?.NamedChildren.FirstOrDefault(),
                "string_value" when node.Parent?.Kind == "import_statement" => node,
                _ => null,
            };
            if (url is null || Unquote(url.Text) is not { } value || !Urls.IsCleartext(value))
            {
                continue;
            }

            var import = node.Ancestors().Any(a => a.Kind == "import_statement");
            yield return import
                ? new WebRuleMatch(
                    node,
                    $"@import loads a stylesheet over plain HTTP ({value}), so anyone on the network can change how the page looks and what it shows (CWE-319). Use https://.")
                : new WebRuleMatch(
                    node,
                    $"url() loads {value} over plain HTTP, so anyone on the network can read or swap it (CWE-319). Use https://.",
                    Severity.Low);
        }
    }

    private static bool IsUrlFunction(WebNode call) =>
        string.Equals(call.NamedChildren.FirstOrDefault(c => c.Kind == "function_name")?.Text, "url", StringComparison.OrdinalIgnoreCase);

    private static string? Unquote(string text)
    {
        var value = text.Trim();
        return value.Length >= 2 && (value[0] is '"' or '\'') && value[^1] == value[0] ? value[1..^1] : value;
    }
}
