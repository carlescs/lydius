using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Elements without their end tag, where HTML needs one: all that follows is inside them. Files for template engines
/// are not checked.
/// </summary>
[LydiusRule(
    "html/unclosed-element",
    FindingKind.Sast,
    "Element that is not closed",
    Severity.Medium,
    "Elements without their end tag, where HTML needs one: all that follows is inside them. Files for template engines are not checked.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Glossary/Element",
    Group = "Reliability")]
public sealed class UnclosedElementRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.Tag.Kind == "start_tag" && !Optional.Contains(element.TagName) && Html.IsStandard(element) && !element.Node.NamedChildren.Any(c => c.Kind == "end_tag" && !c.IsError && c.Text.Length > 0) && !Html.IsTemplate(element.Node.Tree) && !element.Node.Ancestors().Any(a => a.IsError) ? At(element.Tag, $"There is no </{element.TagName}>, so all that follows is inside this.") : null;

    private static readonly HashSet<string> Optional = new(StringComparer.Ordinal)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr", "basefont", "frame", "keygen", "image", "command",
        "li", "p", "td", "th", "tr", "dt", "dd", "option", "optgroup", "thead", "tbody", "tfoot", "colgroup", "caption", "html", "head", "body", "rt", "rp", "rb", "rtc", "plaintext",
    };
}
