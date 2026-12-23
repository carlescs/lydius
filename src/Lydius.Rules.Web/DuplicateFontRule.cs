using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// The same family twice in <c>font-family</c>.
/// </summary>
[LydiusRule(
    "css/duplicate-font",
    FindingKind.Sast,
    "Font listed twice",
    Severity.Low,
    "The same family twice in font-family.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4648",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateFontRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Property(node) == "font-family" && Css.List(Css.Value(node)).Select(f => f.Trim('"', '\'')).ToList() is var families && families.Find(f => f != "monospace" && families.Count(o => string.Equals(o, f, StringComparison.OrdinalIgnoreCase)) > 1) is { } twice ? At(node, $"{twice} is in the list twice. Remove one.") : null;
}
