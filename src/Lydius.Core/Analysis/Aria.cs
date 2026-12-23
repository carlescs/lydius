using System.Globalization;

namespace Lydius.Core.Analysis;

/// <summary>
/// What WAI-ARIA and HTML say about roles and <c>aria-*</c> attributes, for the rules that check HTML and JSX (ADR 0079).
/// Roles come from WAI-ARIA 1.2 and 1.3, DPUB-ARIA and Graphics ARIA; names are compared ignoring case.
/// </summary>
public static class Aria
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

    private static readonly HashSet<string> Attributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "aria-actions", "aria-activedescendant", "aria-atomic", "aria-autocomplete", "aria-braillelabel",
        "aria-brailleroledescription", "aria-busy", "aria-checked", "aria-colcount", "aria-colindex", "aria-colindextext",
        "aria-colspan", "aria-controls", "aria-current", "aria-describedby", "aria-description", "aria-details",
        "aria-disabled", "aria-dropeffect", "aria-errormessage", "aria-expanded", "aria-flowto", "aria-grabbed",
        "aria-haspopup", "aria-hidden", "aria-invalid", "aria-keyshortcuts", "aria-label", "aria-labelledby", "aria-level",
        "aria-live", "aria-modal", "aria-multiline", "aria-multiselectable", "aria-orientation", "aria-owns",
        "aria-placeholder", "aria-posinset", "aria-pressed", "aria-readonly", "aria-relevant", "aria-required",
        "aria-roledescription", "aria-rowcount", "aria-rowindex", "aria-rowindextext", "aria-rowspan", "aria-selected",
        "aria-setsize", "aria-sort", "aria-valuemax", "aria-valuemin", "aria-valuenow", "aria-valuetext",
    };

    private static readonly Dictionary<string, string[]> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        ["checkbox"] = ["aria-checked"],
        ["combobox"] = ["aria-expanded"],
        ["heading"] = ["aria-level"],
        ["menuitemcheckbox"] = ["aria-checked"],
        ["menuitemradio"] = ["aria-checked"],
        ["meter"] = ["aria-valuenow"],
        ["radio"] = ["aria-checked"],
        ["scrollbar"] = ["aria-controls", "aria-valuenow"],
        ["slider"] = ["aria-valuenow"],
        ["switch"] = ["aria-checked"],
    };

    private static readonly Dictionary<string, string> Native = new(StringComparer.OrdinalIgnoreCase)
    {
        ["article"] = "article",
        ["banner"] = "header",
        ["button"] = "button",
        ["checkbox"] = "input type=\"checkbox\"",
        ["complementary"] = "aside",
        ["contentinfo"] = "footer",
        ["heading"] = "h1 to h6",
        ["img"] = "img",
        ["link"] = "a href",
        ["list"] = "ul or ol",
        ["listitem"] = "li",
        ["main"] = "main",
        ["navigation"] = "nav",
        ["progressbar"] = "progress",
        ["radio"] = "input type=\"radio\"",
        ["slider"] = "input type=\"range\"",
        ["table"] = "table",
        ["textbox"] = "input or textarea",
    };

    private static readonly Dictionary<string, string> Implicit = new(StringComparer.OrdinalIgnoreCase)
    {
        ["article"] = "article",
        ["aside"] = "complementary",
        ["button"] = "button",
        ["dialog"] = "dialog",
        ["h1"] = "heading",
        ["h2"] = "heading",
        ["h3"] = "heading",
        ["h4"] = "heading",
        ["h5"] = "heading",
        ["h6"] = "heading",
        ["hr"] = "separator",
        ["li"] = "listitem",
        ["main"] = "main",
        ["nav"] = "navigation",
        ["ol"] = "list",
        ["option"] = "option",
        ["progress"] = "progressbar",
        ["table"] = "table",
        ["textarea"] = "textbox",
        ["ul"] = "list",
    };

    /// <summary>The attributes that only some roles support, for the ones people often put elsewhere.</summary>
    private static readonly Dictionary<string, string[]> SupportedBy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["aria-checked"] = ["checkbox", "menuitemcheckbox", "menuitemradio", "option", "radio", "switch", "treeitem"],
        ["aria-pressed"] = ["button"],
        ["aria-selected"] = ["columnheader", "gridcell", "option", "row", "rowheader", "tab", "treeitem"],
        ["aria-level"] = ["comment", "heading", "listitem", "row", "treeitem", "tablist"],
        ["aria-valuenow"] = ["meter", "progressbar", "scrollbar", "separator", "slider", "spinbutton"],
        ["aria-valuemin"] = ["meter", "progressbar", "scrollbar", "separator", "slider", "spinbutton"],
        ["aria-valuemax"] = ["meter", "progressbar", "scrollbar", "separator", "slider", "spinbutton"],
        ["aria-multiselectable"] = ["grid", "listbox", "tablist", "tree", "treegrid"],
        ["aria-autocomplete"] = ["combobox", "searchbox", "textbox"],
        ["aria-sort"] = ["columnheader", "rowheader"],
        ["aria-modal"] = ["alertdialog", "dialog"],
        ["aria-multiline"] = ["searchbox", "textbox"],
        ["aria-placeholder"] = ["combobox", "searchbox", "textbox"],
    };

    private static readonly Dictionary<string, string[]> Tokens = new(StringComparer.OrdinalIgnoreCase)
    {
        ["aria-autocomplete"] = ["both", "inline", "list", "none"],
        ["aria-checked"] = ["false", "mixed", "true", "undefined"],
        ["aria-current"] = ["date", "false", "location", "page", "step", "time", "true"],
        ["aria-expanded"] = ["false", "true", "undefined"],
        ["aria-haspopup"] = ["dialog", "false", "grid", "listbox", "menu", "tree", "true"],
        ["aria-hidden"] = ["false", "true", "undefined"],
        ["aria-invalid"] = ["false", "grammar", "spelling", "true"],
        ["aria-live"] = ["assertive", "off", "polite"],
        ["aria-orientation"] = ["horizontal", "undefined", "vertical"],
        ["aria-pressed"] = ["false", "mixed", "true", "undefined"],
        ["aria-selected"] = ["false", "true", "undefined"],
        ["aria-sort"] = ["ascending", "descending", "none", "other"],
    };

    private static readonly HashSet<string> Booleans = new(StringComparer.OrdinalIgnoreCase)
    {
        "aria-atomic", "aria-busy", "aria-disabled", "aria-modal", "aria-multiline", "aria-multiselectable", "aria-readonly", "aria-required",
    };

    private static readonly HashSet<string> Numbers = new(StringComparer.OrdinalIgnoreCase)
    {
        "aria-colcount", "aria-colindex", "aria-colspan", "aria-level", "aria-posinset", "aria-rowcount", "aria-rowindex", "aria-rowspan",
        "aria-setsize", "aria-valuemax", "aria-valuemin", "aria-valuenow",
    };

    private static readonly HashSet<string> Interactive = new(StringComparer.OrdinalIgnoreCase)
    {
        "button", "checkbox", "combobox", "gridcell", "link", "listbox", "menuitem", "menuitemcheckbox", "menuitemradio", "option", "radio",
        "searchbox", "slider", "spinbutton", "switch", "tab", "textbox", "treeitem",
    };

    /// <summary>The <c>autocomplete</c> values of HTML, without the ones that only go before others.</summary>
    private static readonly HashSet<string> AutofillFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "on", "off", "name", "honorific-prefix", "given-name", "additional-name", "family-name", "honorific-suffix", "nickname", "username",
        "new-password", "current-password", "one-time-code", "organization-title", "organization", "street-address", "address-line1",
        "address-line2", "address-line3", "address-level4", "address-level3", "address-level2", "address-level1", "country", "country-name",
        "postal-code", "cc-name", "cc-given-name", "cc-additional-name", "cc-family-name", "cc-number", "cc-exp", "cc-exp-month",
        "cc-exp-year", "cc-csc", "cc-type", "transaction-currency", "transaction-amount", "language", "bday", "bday-day", "bday-month",
        "bday-year", "sex", "url", "photo", "tel", "tel-country-code", "tel-national", "tel-area-code", "tel-local", "tel-extension",
        "email", "impp", "webauthn",
    };

    public static bool IsRole(string role) => Roles.Contains(role);

    public static bool IsAttribute(string name) => Attributes.Contains(name);

    /// <summary>Whether users act on elements with this role.</summary>
    public static bool IsInteractiveRole(string role) => Interactive.Contains(role);

    /// <summary>The attributes an element with this role must have.</summary>
    public static IReadOnlyList<string> RequiredAttributes(string role) => Required.GetValueOrDefault(role, []);

    /// <summary>The HTML element that has this role by itself; null when there is none.</summary>
    public static string? NativeElement(string role) => Native.GetValueOrDefault(role);

    /// <summary>The role that this element has without a <c>role</c> attribute; null when it has none or it depends on more.</summary>
    public static string? ImplicitRole(string tag) => Implicit.GetValueOrDefault(tag);

    /// <summary>False when the attribute is one that this role does not support.</summary>
    public static bool Supports(string role, string attribute) => !SupportedBy.TryGetValue(attribute, out var roles) || roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether a constant value is one that the attribute accepts.</summary>
    public static bool IsValue(string attribute, string value)
    {
        value = value.Trim();
        if (Tokens.TryGetValue(attribute, out var tokens))
        {
            return tokens.Contains(value, StringComparer.OrdinalIgnoreCase);
        }

        return Booleans.Contains(attribute) ? value.Equals("true", StringComparison.OrdinalIgnoreCase) || value.Equals("false", StringComparison.OrdinalIgnoreCase)
            : !Numbers.Contains(attribute) || double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }

    /// <summary>Whether <c>autocomplete</c> has a value that browsers know: a field, after an optional section, address and contact type.</summary>
    public static bool IsAutocomplete(string value)
    {
        var words = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words.Count > 1 && words[^1].Equals("webauthn", StringComparison.OrdinalIgnoreCase))
        {
            words.RemoveAt(words.Count - 1);
        }

        return words.Count == 0 || AutofillFields.Contains(words[^1]) && words.Take(words.Count - 1).All(w =>
            w.StartsWith("section-", StringComparison.OrdinalIgnoreCase) || w.ToLowerInvariant() is "shipping" or "billing" or "home" or "work" or "mobile" or "fax" or "pager");
    }
}
