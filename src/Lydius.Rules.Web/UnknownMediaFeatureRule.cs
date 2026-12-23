using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>@media (min-widht: 100px)</c>: the condition is never true.
/// </summary>
[LydiusRule(
    "css/unknown-media-feature",
    FindingKind.Sast,
    "Media feature that CSS does not have",
    Severity.Medium,
    "@media (min-widht: 100px): the condition is never true.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4661",
    Group = "Reliability")]
public sealed class UnknownMediaFeatureRule() : CssNodeRule("feature_name")
{
    protected override WebRuleMatch? Check(WebNode node)
    {
        if (node.Ancestors().FirstOrDefault(a => a.Kind is "media_statement" or "supports_statement" or "at_rule" or "import_statement") is { Kind: "media_statement" } && node.Text.ToLowerInvariant() is var name && !name.StartsWith('-') && !Features.Contains(name.StartsWith("min-", StringComparison.Ordinal) || name.StartsWith("max-", StringComparison.Ordinal) ? name[4..] : name) && !Css.IsDynamic(node.Parent!.Text) && !node.Ancestors().Any(a => a.IsError))
        {
            return At(node, $"Browsers do not know {node.Text}, so the condition is never true.");
        }

        return null;
    }

    private static readonly HashSet<string> Features = new(StringComparer.Ordinal)
    {
        "width", "height", "aspect-ratio", "orientation", "resolution", "scan", "grid", "update", "overflow-block", "overflow-inline", "color", "color-index", "monochrome",
        "color-gamut", "pointer", "hover", "any-pointer", "any-hover", "prefers-reduced-motion", "prefers-color-scheme", "prefers-contrast", "prefers-reduced-transparency",
        "prefers-reduced-data", "inverted-colors", "scripting", "forced-colors", "dynamic-range", "video-dynamic-range", "video-color-gamut", "display-mode", "environment-blending",
        "nav-controls", "horizontal-viewport-segments", "vertical-viewport-segments", "device-width", "device-height", "device-aspect-ratio", "light-level", "device-posture", "shape",
    };
}
