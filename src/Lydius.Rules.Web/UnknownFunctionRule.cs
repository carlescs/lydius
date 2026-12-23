using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>transform: rotateAll(…)</c>: browsers ignore the whole declaration. Vendor prefixes and functions of your own
/// are left out.
/// </summary>
[LydiusRule(
    "css/unknown-function",
    FindingKind.Sast,
    "Function that CSS does not have",
    Severity.Medium,
    "transform: rotateAll(…): browsers ignore the whole declaration. Vendor prefixes and functions of your own are left out.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9448",
    Group = "Reliability")]
public sealed class UnknownFunctionRule() : CssNodeRule("call_expression")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "function_name" } name && char.IsAsciiLetter(name.Text[0]) && !CssNames.Functions.Contains(name.Text) && !name.Text.Contains('.', StringComparison.Ordinal) && node.Ancestors().FirstOrDefault(a => a.Kind == "declaration") is { } declaration && Css.Property(declaration) is { Length: > 0 } property && property[0] != '-' && property is not ("filter" or "behavior") && name.Text.ToLowerInvariant() is not ("theme" or "expression" or "screen" or "spacing") && Css.IsPlain(node.Tree) && !node.Ancestors().Any(a => a.IsError) ? At(name, $"Browsers do not know {name.Text}(), so they ignore this.") : null;
}
