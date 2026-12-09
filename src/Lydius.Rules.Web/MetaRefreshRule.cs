using System.Globalization;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;meta http-equiv="refresh"&gt;</c> with a delay: the page reloads or moves on by itself before users have
/// finished reading or filling it in, and they cannot stop it. A delay of 0 (an immediate redirect) and delays over 20
/// hours are left out, as in axe-core.
/// </summary>
[LydiusRule(
    "html/meta-refresh",
    FindingKind.Sast,
    "Timed refresh",
    Severity.Low,
    "<meta http-equiv=\"refresh\"> that reloads or redirects the page after a delay (WCAG 2.2.1, 3.2.5).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/timing-adjustable.html",
    Group = "Accessibility")]
public sealed class MetaRefreshRule : IHtmlRule
{
    private const double MaxDelaySeconds = 72000;

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.TagName != "meta" || !string.Equals(element.Value("http-equiv"), "refresh", StringComparison.OrdinalIgnoreCase)
                || element.Value("content") is not { } content)
            {
                continue;
            }

            var separator = content.IndexOfAny([';', ',']);
            var delay = (separator < 0 ? content : content[..separator]).Trim();
            if (double.TryParse(delay, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds)
                && seconds > 0 && seconds <= MaxDelaySeconds)
            {
                var action = separator < 0 ? "reloads" : "redirects";
                yield return new WebRuleMatch(
                    element.Tag,
                    $"This page {action} itself after {delay} seconds, which users cannot stop or extend (WCAG 2.2.1). Redirect at once (content=\"0; url=...\") on the server, or let users choose.");
            }
        }
    }
}
