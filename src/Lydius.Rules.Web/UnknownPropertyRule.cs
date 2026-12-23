using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Property names that no browser knows, often a typing error. Vendor prefixes and custom properties are left out.
/// </summary>
[LydiusRule(
    "css/unknown-property",
    FindingKind.Sast,
    "Property that CSS does not have",
    Severity.Medium,
    "Property names that no browser knows, often a typing error. Vendor prefixes and custom properties are left out.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4654",
    Group = "Reliability")]
public sealed class UnknownPropertyRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Property(node) is { Length: > 0 } property && char.IsAsciiLetter(property[0]) && !CssNames.Properties.Contains(property) && property is not ("composes" or "filter" or "zoom") && Css.Owner(node) is { } owner && Css.AtRule(owner) is "" or "media" or "supports" or "layer" or "container" or "page" && owner.Kind != "keyframes_statement" && !Css.Selectors(owner).StartsWith(":export", StringComparison.Ordinal) && !Css.Selectors(owner).StartsWith(":import", StringComparison.Ordinal) && Css.IsPlain(node.Tree) && !node.Ancestors().Any(a => a.IsError || Css.AtRule(a) is "font-feature-values" or "function") ? At(node, $"Browsers do not know {property}, so they ignore this.") : null;
}
