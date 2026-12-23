using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>grid-gap</c>, <c>page-break-after</c>, <c>word-break: break-word</c>, <c>overflow: overlay</c> and others with
/// a successor.
/// </summary>
[LydiusRule(
    "css/deprecated-feature",
    FindingKind.Sast,
    "Property or value that CSS dropped",
    Severity.Info,
    "grid-gap, page-break-after, word-break: break-word, overflow: overlay and others with a successor.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-1874",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DeprecatedFeatureRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node)
    {
        if (Css.Property(node) is var property && (Successors.TryGetValue(property, out var successor) ? successor : (property, Css.Value(node).ToLowerInvariant()) switch { ("word-break", "break-word") => "overflow-wrap: anywhere", ("overflow" or "overflow-x" or "overflow-y", "overlay") => "auto", ("text-rendering", "optimizespeed") => null, _ => null }) is { } better && Css.AtRule(Css.Owner(node)).Length == 0 && !Css.Declarations(node.Parent).Exists(d => Css.Property(d) == better))
        {
            return At(node, $"This is deprecated. Use {better}.");
        }

        return null;
    }

    private static readonly Dictionary<string, string> Successors = new(StringComparer.Ordinal)
    {
        ["grid-gap"] = "gap",
        ["grid-row-gap"] = "row-gap",
        ["grid-column-gap"] = "column-gap",
        ["page-break-after"] = "break-after",
        ["page-break-before"] = "break-before",
        ["page-break-inside"] = "break-inside",
        ["ime-mode"] = "nothing",
        ["scroll-snap-coordinate"] = "scroll-snap-align",
        ["scroll-snap-destination"] = "scroll-padding",
        ["box-flex"] = "flex",
    };
}
