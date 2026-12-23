using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>bgcolor</c>, <c>align</c>, <c>valign</c>, <c>cellpadding</c> and other attributes that CSS replaces.
/// </summary>
[LydiusRule(
    "html/obsolete-attribute",
    FindingKind.Sast,
    "Attribute that HTML dropped",
    Severity.Info,
    "bgcolor, align, valign, cellpadding and other attributes that CSS replaces.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-1827",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ObsoleteAttributeRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        Html.IsStandard(element) && element.Attributes.FirstOrDefault(a => IsObsolete(element.TagName, a.Name.ToLowerInvariant())) is { } attribute && !IsMail(element.Node.Tree) ? At(attribute.Node, $"HTML dropped {attribute.Name}. Use CSS.") : null;

    private static bool IsObsolete(string tag, string attribute) => attribute switch
    {
        "bgcolor" => tag is "table" or "tr" or "td" or "th" or "body" or "thead" or "tbody" or "tfoot",
        "align" => tag is "table" or "tr" or "td" or "th" or "p" or "div" or "img" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "hr" or "caption" or "iframe" or "object" or "thead" or "tbody" or "tfoot" or "legend" or "input" or "col",
        "valign" => tag is "tr" or "td" or "th" or "thead" or "tbody" or "tfoot" or "col",
        "cellpadding" or "cellspacing" or "frame" or "rules" => tag == "table",
        "border" => tag is "img" or "object",
        "nowrap" => tag is "td" or "th",
        "link" or "vlink" or "alink" or "text" or "background" or "marginheight" or "marginwidth" => tag == "body",
        "hspace" or "vspace" => tag is "img" or "object" or "iframe",
        "frameborder" or "scrolling" or "marginheight" or "marginwidth" => tag == "iframe",
        "clear" => tag == "br",
        "noshade" or "size" or "color" => tag == "hr",
        "language" => tag == "script",
        "compact" => tag is "ul" or "ol" or "dl",
        "name" => tag is "a" or "img",
        _ => false,
    };

    /// <summary>Mail programs still need them.</summary>
    private static bool IsMail(WebSyntaxTree tree) => tree.Text.Contains("urn:schemas-microsoft-com", StringComparison.Ordinal) || tree.Text.Contains("mso-", StringComparison.Ordinal);
}
