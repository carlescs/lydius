using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>transition: all</c>: it also animates what you did not think of, and costs more.
/// </summary>
[LydiusRule(
    "css/transition-all",
    FindingKind.Sast,
    "Transition of all properties",
    Severity.Info,
    "transition: all: it also animates what you did not think of, and costs more.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9449",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TransitionAllRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Property(node) is "transition" or "transition-property" && Css.List(Css.Value(node)).Exists(p => p.Split(' ').Contains("all", StringComparer.OrdinalIgnoreCase)) ? At(node, "Name the properties to animate.") : null;
}
