using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>role</c> values that name no WAI-ARIA role (typos such as <c>role="buton"</c>, abstract roles such as
/// <c>widget</c>): browsers ignore them, and the element keeps the role it had. A list of roles is fine when one of them
/// is known (the others are fallbacks). Roles come from WAI-ARIA 1.2 and 1.3, DPUB-ARIA and Graphics ARIA, compared
/// ignoring case; bound and interpolated values are left out.
/// </summary>
[LydiusRule(
    "html/invalid-aria-role",
    FindingKind.Sast,
    "Unknown ARIA role",
    Severity.Low,
    "role attributes with no valid WAI-ARIA role (WCAG 4.1.2).",
    HelpUri = "https://www.w3.org/TR/wai-aria-1.2/#role_definitions",
    Group = "Accessibility")]
public sealed class InvalidAriaRoleRule : IHtmlRule
{
    private static readonly HashSet<string> Roles = new(StringComparer.OrdinalIgnoreCase)
    {
        "alert", "alertdialog", "application", "article", "banner", "blockquote", "button", "caption", "cell", "checkbox",
        "code", "columnheader", "combobox", "comment", "complementary", "contentinfo", "definition", "deletion", "dialog",
        "directory", "document", "emphasis", "feed", "figure", "form", "generic", "grid", "gridcell", "group", "heading",
        "image", "img", "insertion", "link", "list", "listbox", "listitem", "log", "main", "mark", "marquee", "math", "menu",
        "menubar", "menuitem", "menuitemcheckbox", "menuitemradio", "meter", "navigation", "none", "note", "option",
        "paragraph", "presentation", "progressbar", "radio", "radiogroup", "region", "row", "rowgroup", "rowheader",
        "scrollbar", "search", "searchbox", "sectionfooter", "sectionheader", "separator", "slider", "spinbutton", "status",
        "strong", "subscript", "suggestion", "superscript", "switch", "tab", "table", "tablist", "tabpanel", "term",
        "textbox", "time", "timer", "toolbar", "tooltip", "tree", "treegrid", "treeitem",

        // DPUB-ARIA
        "doc-abstract", "doc-acknowledgments", "doc-afterword", "doc-appendix", "doc-backlink", "doc-biblioentry",
        "doc-bibliography", "doc-biblioref", "doc-chapter", "doc-colophon", "doc-conclusion", "doc-cover", "doc-credit",
        "doc-credits", "doc-dedication", "doc-endnote", "doc-endnotes", "doc-epigraph", "doc-epilogue", "doc-errata",
        "doc-example", "doc-footnote", "doc-foreword", "doc-glossary", "doc-glossref", "doc-index", "doc-introduction",
        "doc-noteref", "doc-notice", "doc-pagebreak", "doc-pagefooter", "doc-pageheader", "doc-pagelist", "doc-part",
        "doc-preface", "doc-prologue", "doc-pullquote", "doc-qna", "doc-subtitle", "doc-tip", "doc-toc",

        // Graphics ARIA
        "graphics-document", "graphics-object", "graphics-symbol",
    };

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.Attribute("role") is not { Value: { } value } attribute || value.Contains("{{", StringComparison.Ordinal))
            {
                continue;
            }

            var tokens = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 0 && !tokens.Any(Roles.Contains))
            {
                yield return new WebRuleMatch(
                    attribute.Node,
                    $"role=\"{value.Trim()}\" is not a WAI-ARIA role, so browsers ignore it (WCAG 4.1.2). Use a role from the WAI-ARIA specification, or a native element.");
            }
        }
    }
}
