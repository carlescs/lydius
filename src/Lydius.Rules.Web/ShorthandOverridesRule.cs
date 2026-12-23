using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>padding-left</c> followed by <c>padding</c> in the same rule: the first has no effect.
/// </summary>
[LydiusRule(
    "css/shorthand-overrides",
    FindingKind.Sast,
    "Shorthand that overrides the property before it",
    Severity.Medium,
    "padding-left followed by padding in the same rule: the first has no effect.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4657",
    Group = "Reliability")]
public sealed class ShorthandOverridesRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Longhands.TryGetValue(Css.Property(node), out var prefixes) && !Css.IsImportant(node) && Css.Declarations(node.Parent).TakeWhile(d => !d.Equals(node)).FirstOrDefault(d => !Css.IsImportant(d) && Css.Property(d) is var name && name != Css.Property(node) && Array.Exists(prefixes, p => name.StartsWith(p, StringComparison.Ordinal))) is { } lost ? At(node, $"This overrides {Css.Property(lost)} on line {lost.StartLine}. Put {Css.Property(node)} first.") : null;

    private static readonly Dictionary<string, string[]> Longhands = new(StringComparer.Ordinal)
    {
        ["margin"] = ["margin-top", "margin-right", "margin-bottom", "margin-left"],
        ["padding"] = ["padding-top", "padding-right", "padding-bottom", "padding-left"],
        ["background"] = ["background-color", "background-image", "background-position", "background-repeat", "background-size", "background-attachment", "background-origin"],
        ["font"] = ["font-family", "font-size", "font-weight", "font-style", "font-variant", "line-height"],
        ["border"] = ["border-top", "border-right", "border-bottom", "border-left", "border-width", "border-style", "border-color"],
        ["border-radius"] = ["border-top-left-radius", "border-top-right-radius", "border-bottom-left-radius", "border-bottom-right-radius"],
        ["outline"] = ["outline-width", "outline-style", "outline-color"],
        ["list-style"] = ["list-style-type", "list-style-position", "list-style-image"],
        ["flex"] = ["flex-grow", "flex-shrink", "flex-basis"],
        ["transition"] = ["transition-property", "transition-duration", "transition-timing-function", "transition-delay"],
        ["animation"] = ["animation-name", "animation-duration", "animation-timing-function", "animation-delay", "animation-iteration-count", "animation-direction", "animation-fill-mode"],
        ["overflow"] = ["overflow-x", "overflow-y"],
        ["gap"] = ["row-gap", "column-gap"],
    };
}
