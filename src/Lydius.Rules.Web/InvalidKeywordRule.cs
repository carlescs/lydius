using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Keywords that <c>display</c>, <c>position</c>, <c>float</c>, <c>text-align</c> and similar properties do not know.
/// </summary>
[LydiusRule(
    "css/invalid-keyword",
    FindingKind.Sast,
    "Value that a property does not have",
    Severity.Medium,
    "Keywords that display, position, float, text-align and similar properties do not know.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9424",
    Group = "Reliability")]
public sealed class InvalidKeywordRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Keywords.TryGetValue(Css.Property(node), out var known) && Css.Value(node).ToLowerInvariant() is { Length: > 0 } value && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') && value[0] != '-' && !known.Contains(value) && value is not ("inherit" or "initial" or "unset" or "revert" or "revert-layer") && Css.IsPlain(node.Tree) ? At(node, $"{Css.Property(node)} has no value {value}, so browsers ignore this.") : null;

    private static readonly Dictionary<string, string[]> Keywords = new(StringComparer.Ordinal)
    {
        ["position"] = ["static", "relative", "absolute", "fixed", "sticky"],
        ["float"] = ["left", "right", "none", "inline-start", "inline-end", "footnote"],
        ["clear"] = ["left", "right", "both", "none", "inline-start", "inline-end"],
        ["visibility"] = ["visible", "hidden", "collapse"],
        ["box-sizing"] = ["border-box", "content-box", "padding-box"],
        ["flex-direction"] = ["row", "row-reverse", "column", "column-reverse"],
        ["flex-wrap"] = ["nowrap", "wrap", "wrap-reverse", "balance"],
        ["text-align"] = ["left", "right", "center", "justify", "start", "end", "match-parent", "justify-all"],
        ["text-transform"] = ["none", "capitalize", "uppercase", "lowercase", "full-width", "full-size-kana", "math-auto"],
        ["pointer-events"] = ["auto", "none", "all", "fill", "stroke", "painted", "visible", "visiblepainted", "visiblefill", "visiblestroke", "bounding-box"],
        ["border-collapse"] = ["collapse", "separate"],
        ["table-layout"] = ["auto", "fixed"],
        ["object-fit"] = ["fill", "contain", "cover", "none", "scale-down"],
        ["font-style"] = ["normal", "italic", "oblique", "left", "right"],
        ["white-space"] = ["normal", "nowrap", "pre", "pre-wrap", "pre-line", "break-spaces", "collapse", "preserve", "wrap", "balance", "pretty"],
        ["display"] =
        [
            "none", "block", "inline", "inline-block", "flex", "inline-flex", "grid", "inline-grid", "contents", "flow-root", "flow", "table", "inline-table", "table-row",
            "table-cell", "table-column", "table-column-group", "table-header-group", "table-footer-group", "table-row-group", "table-caption", "list-item", "run-in", "ruby",
            "ruby-base", "ruby-text", "ruby-base-container", "ruby-text-container", "math", "box", "inline-box", "grid-lanes", "inline-grid-lanes", "masonry",
        ],
    };
}
