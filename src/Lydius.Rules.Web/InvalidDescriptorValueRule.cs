using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>font-display</c> and <c>inherits</c> with other values than those CSS has.
/// </summary>
[LydiusRule(
    "css/invalid-descriptor-value",
    FindingKind.Sast,
    "Descriptor with a value it does not have",
    Severity.Medium,
    "font-display and inherits with other values than those CSS has.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8775",
    Group = "Reliability")]
public sealed class InvalidDescriptorValueRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Owner(node) is { Kind: "at_rule" } && Css.Value(node).ToLowerInvariant() is var value && !Css.IsDynamic(value) && (Css.Property(node) switch { "font-display" => value is not ("auto" or "block" or "swap" or "fallback" or "optional"), "inherits" => value is not ("true" or "false"), _ => false }) ? At(node, $"{Css.Property(node)} has no value {value}, so browsers ignore this.") : null;
}
