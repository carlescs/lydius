using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;center&gt;</c>, <c>&lt;font&gt;</c>, <c>&lt;big&gt;</c>, <c>&lt;strike&gt;</c>, <c>&lt;tt&gt;</c>,
/// <c>&lt;frameset&gt;</c> and others.
/// </summary>
[LydiusRule(
    "html/obsolete-element",
    FindingKind.Sast,
    "Element that HTML dropped",
    Severity.Low,
    "<center>, <font>, <big>, <strike>, <tt>, <frameset> and others.",
    HelpUri = "https://html.spec.whatwg.org/multipage/obsolete.html",
    Group = "Maintainability")]
public sealed class ObsoleteElementRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        Successors.TryGetValue(element.TagName, out var successor) && !element.Ancestors().Any(a => a.TagName is "svg" or "math") ? At(element.Tag, $"HTML dropped <{element.TagName}>. Use {successor}.") : null;

    private static readonly Dictionary<string, string> Successors = new(StringComparer.Ordinal)
    {
        ["acronym"] = "<abbr>",
        ["applet"] = "<object>",
        ["basefont"] = "CSS",
        ["big"] = "CSS",
        ["center"] = "CSS",
        ["dir"] = "<ul>",
        ["font"] = "CSS",
        ["frame"] = "<iframe> or CSS",
        ["frameset"] = "<iframe> or CSS",
        ["listing"] = "<pre>",
        ["nobr"] = "CSS",
        ["noframes"] = "<iframe> or CSS",
        ["plaintext"] = "<pre>",
        ["strike"] = "<s> or <del>",
        ["tt"] = "<code> or CSS",
        ["xmp"] = "<pre>",
    };
}
