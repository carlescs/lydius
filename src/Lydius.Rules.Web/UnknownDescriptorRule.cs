using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Declarations in <c>@font-face</c>, <c>@property</c> and <c>@counter-style</c> that mean nothing there.
/// </summary>
[LydiusRule(
    "css/unknown-descriptor",
    FindingKind.Sast,
    "Descriptor that an at-rule does not have",
    Severity.Medium,
    "Declarations in @font-face, @property and @counter-style that mean nothing there.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8770",
    Group = "Reliability")]
public sealed class UnknownDescriptorRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Owner(node) is { Kind: "at_rule" } rule && Known.TryGetValue(Css.AtRule(rule), out var known) && Css.Property(node) is { Length: > 0 } name && name[0] != '-' && !known.Contains(name) ? At(node, $"@{Css.AtRule(rule)} has no {name}, so browsers ignore this.") : null;

    private static readonly Dictionary<string, string[]> Known = new(StringComparer.Ordinal)
    {
        ["font-face"] = ["ascent-override", "descent-override", "font-display", "font-family", "font-feature-settings", "font-language-override", "font-named-instance", "font-stretch", "font-width", "font-style", "font-variant", "font-variation-settings", "font-weight", "line-gap-override", "size-adjust", "src", "unicode-range", "subscript-position-override", "subscript-size-override", "superscript-position-override", "superscript-size-override"],
        ["property"] = ["syntax", "inherits", "initial-value"],
        ["counter-style"] = ["additive-symbols", "fallback", "negative", "pad", "prefix", "range", "speak-as", "suffix", "symbols", "system"],
    };
}
