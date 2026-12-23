using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;webview&gt;</c> with <c>disablewebsecurity</c>, <c>nodeintegration</c>, or <c>sandbox=no</c> and
/// <c>webSecurity=no</c> in <c>webpreferences</c>.
/// </summary>
[LydiusRule(
    "html/webview-without-protection",
    FindingKind.Sast,
    "Electron webview without its protection",
    Severity.High,
    "<webview> with disablewebsecurity, nodeintegration, or sandbox=no and webSecurity=no in webpreferences.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-7071",
    Group = "Security configuration")]
public sealed partial class WebviewWithoutProtectionRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "webview" && element.Attributes.FirstOrDefault(a => a.Name.ToLowerInvariant() is "disablewebsecurity" or "nodeintegration" || a.Name.Equals("webpreferences", StringComparison.OrdinalIgnoreCase) && a.Value is { } value && Off().IsMatch(value)) is { } attribute ? At(attribute.Node, "The page in it can reach the computer, or other sites. Remove this.") : null;

    [GeneratedRegex(@"\b(?:sandbox|webSecurity|contextIsolation)\s*=\s*(?:no|0|false)\b|\bnodeIntegration\s*=\s*(?:yes|1|true)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Off();
}
