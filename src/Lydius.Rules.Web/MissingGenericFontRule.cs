using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>font-family</c> and <c>font</c> lists that do not end with a generic family such as <c>sans-serif</c> (icon
/// fonts are left out).
/// </summary>
[LydiusRule(
    "css/missing-generic-font",
    FindingKind.Sast,
    "Fonts without a generic family",
    Severity.Low,
    "font-family and font lists that do not end with a generic family such as sans-serif (icon fonts are left out).",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4649",
    Group = "Reliability")]
public sealed partial class MissingGenericFontRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Property(node) is ("font-family" or "font") and var property && Css.AtRule(Css.Owner(node)).Length == 0 && Css.Value(node) is { Length: > 0 } value && !Css.IsDynamic(value) && Css.List(value) is var families && !(property == "font" && !value.Contains(' ', StringComparison.Ordinal)) && !families.Exists(f => Generic().IsMatch(f)) && !Icons().IsMatch(value) && !value.StartsWith("0/0", StringComparison.Ordinal) && !value.Contains('=', StringComparison.Ordinal) ? At(node, "Without these fonts the browser takes any. End with serif, sans-serif or monospace.") : null;

    [GeneratedRegex(@"(?:^|\s)(?:serif|sans-serif|cursive|fantasy|monospace|system-ui|ui-[\w-]+|math|emoji|fangsong|-apple-system|inherit|initial|unset|revert|revert-layer|caption|icon|menu|message-box|small-caption|status-bar)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Generic();

    [GeneratedRegex(@"icon|glyph|symbol|awesome|emoji|material|codicon|math|fallback|katex", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Icons();
}
