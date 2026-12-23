using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;meta http-equiv="Content-Security-Policy"&gt;</c> with <c>'unsafe-inline'</c> or <c>'unsafe-eval'</c> for
/// scripts, or any host.
/// </summary>
[LydiusRule(
    "html/weak-csp",
    FindingKind.Sast,
    "Content security policy that allows too much",
    Severity.Medium,
    "<meta http-equiv=\"Content-Security-Policy\"> with 'unsafe-inline' or 'unsafe-eval' for scripts, or any host.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-7039",
    Group = "Security configuration")]
public sealed class WeakCspRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "meta" && string.Equals(element.Value("http-equiv"), "Content-Security-Policy", StringComparison.OrdinalIgnoreCase) && element.Value("content") is { } policy && !Html.IsDynamic(policy) && Scripts(policy) is { } sources && Array.Find(sources, s => s is "'unsafe-inline'" or "'unsafe-eval'" or "*" or "http:" or "https:" or "data:") is { } weak && !(weak == "'unsafe-inline'" && Array.Exists(sources, s => s.StartsWith("'nonce-", StringComparison.Ordinal) || s.StartsWith("'sha", StringComparison.Ordinal) || s == "'strict-dynamic'")) ? At(element.Tag, $"With {weak} an attacker's script still runs. Name the hosts, or use a nonce or hash.") : null;

    private static string[]? Scripts(string policy)
    {
        var directives = policy.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(d => d.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Where(d => d.Length > 1).ToList();
        return (directives.Find(d => d[0] == "script-src") ?? directives.Find(d => d[0] == "default-src"))?[1..];
    }
}
