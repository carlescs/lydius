using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Files with animations that move things and no <c>prefers-reduced-motion</c>.
/// </summary>
[LydiusRule(
    "css/motion-without-preference",
    FindingKind.Sast,
    "Movement for readers who asked for less",
    Severity.Low,
    "Files with animations that move things and no prefers-reduced-motion.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9440",
    Group = "Accessibility",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MotionWithoutPreferenceRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Text.Contains("prefers-reduced-motion", StringComparison.OrdinalIgnoreCase)
            || tree.Nodes("keyframes_statement").FirstOrDefault(k => k.Descendants("declaration").Any(d => Css.Property(d) is "transform" or "translate" or "scale" or "rotate" or "top" or "left" or "right" or "bottom" or "margin-left" or "margin-top")) is not { } moving
            ? [] : [new WebRuleMatch(moving, "Movement makes some readers ill. Turn it off in @media (prefers-reduced-motion: reduce).")];
    }
}
