using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>@font-face</c> with a file and without <c>font-display</c>: the text is invisible while it loads.
/// </summary>
[LydiusRule(
    "css/missing-font-display",
    FindingKind.Sast,
    "Web font that hides the text",
    Severity.Info,
    "@font-face with a file and without font-display: the text is invisible while it loads.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9441",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class MissingFontDisplayRule() : CssNodeRule("at_rule")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.AtRule(node) == "font-face" && Css.Declarations(node) is var declarations && declarations.Exists(d => Css.Property(d) == "src" && Css.Value(d).Contains("url(", StringComparison.OrdinalIgnoreCase)) && !declarations.Exists(d => Css.Property(d) == "font-display") && !declarations.Exists(d => Css.Property(d) == "font-family" && Css.Value(d).Contains("icon", StringComparison.OrdinalIgnoreCase)) ? At(node, "Add font-display: swap, so that readers see the text while it loads.") : null;
}
