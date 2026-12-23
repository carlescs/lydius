using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>(min-width: 100)</c> without a unit, and <c>(orientation: horizontal)</c>.
/// </summary>
[LydiusRule(
    "css/invalid-media-value",
    FindingKind.Sast,
    "Media feature with a value it does not have",
    Severity.Medium,
    "(min-width: 100) without a unit, and (orientation: horizontal).",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9452",
    Group = "Reliability")]
public sealed partial class InvalidMediaValueRule() : CssNodeRule("feature_query")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.Ancestors().FirstOrDefault(a => a.Kind is "media_statement" or "supports_statement" or "at_rule") is { Kind: "media_statement" } && Feature().Match(node.Text) is { Success: true } match && match.Groups[2].Value.Trim().ToLowerInvariant() is var value && !Css.IsDynamic(value) && (match.Groups[1].Value.ToLowerInvariant() switch
        {
            "min-width" or "max-width" or "width" or "min-height" or "max-height" or "height" => value.Length > 0 && value.All(char.IsAsciiDigit) && value.Trim('0').Length > 0,
            "orientation" => value is not ("portrait" or "landscape"),
            "prefers-color-scheme" => value is not ("light" or "dark" or "no-preference"),
            "prefers-reduced-motion" or "prefers-reduced-transparency" or "prefers-reduced-data" => value is not ("reduce" or "no-preference"),
            "hover" or "any-hover" => value is not ("hover" or "none"),
            "pointer" or "any-pointer" => value is not ("coarse" or "fine" or "none"),
            _ => false,
        }) ? At(node, $"{match.Groups[1].Value} has no value {value}, so the condition is never true.") : null;

    [GeneratedRegex(@"^\(\s*([\w-]+)\s*:\s*([^()]*)\)$", RegexOptions.CultureInvariant)]
    private static partial Regex Feature();
}
