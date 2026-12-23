using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>linear-gradient(top, …)</c>: without a prefix the direction is <c>to top</c> or an angle.
/// </summary>
[LydiusRule(
    "css/invalid-gradient-direction",
    FindingKind.Sast,
    "Gradient direction that is not valid",
    Severity.Medium,
    "linear-gradient(top, …): without a prefix the direction is to top or an angle.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4651",
    Group = "Reliability")]
public sealed class InvalidGradientDirectionRule() : CssNodeRule("call_expression")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text.ToLowerInvariant() is "linear-gradient" or "repeating-linear-gradient" && node.NamedChildren.Skip(1).FirstOrDefault()?.Text is { Length: > 2 } arguments && Css.List(arguments[1..^1])[0].ToLowerInvariant() is var first && (Sides.Contains(first) || first.StartsWith("to ", StringComparison.Ordinal) && !ValidSides.Contains(first)) ? At(node, "Browsers ignore this gradient. Write to top, to right, to bottom or to left, or an angle.") : null;

    private static readonly string[] Sides = ["top", "right", "bottom", "left", "top left", "top right", "bottom left", "bottom right", "left top", "right top", "left bottom", "right bottom"];
    private static readonly string[] ValidSides = [.. Sides.Select(s => $"to {s}")];
}
