using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>+</c> and <c>-</c> in <c>calc()</c> without a space on both sides: browsers ignore the whole declaration.
/// </summary>
[LydiusRule(
    "css/calc-spacing",
    FindingKind.Sast,
    "Calculation without spaces",
    Severity.Medium,
    "+ and - in calc() without a space on both sides: browsers ignore the whole declaration.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4650",
    Group = "Reliability")]
public sealed partial class CalcSpacingRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Blanked(Css.Value(node)) is var value && Calc().IsMatch(value) && Variables().Replace(value, "0") is var plain && Unspaced().IsMatch(plain, Calc().Match(plain).Index) ? At(node, "Browsers ignore this. Put a space on both sides of + and -.") : null;

    [GeneratedRegex(@"\b(?:calc|min|max|clamp)\(", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Calc();

    [GeneratedRegex(@"(?:var|env|attr)\([^()]*\)|--[\w-]+|#[0-9a-f]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Variables();

    [GeneratedRegex(@"(?:\d|\d(?:%|px|r?em|v[hw]|vmin|vmax|ch|ex|pt|cm|mm|in|fr|deg|m?s)|\))(?:[+-](?=[\d(.\s])|\s+[+-](?=[\d(.]))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Unspaced();
}
