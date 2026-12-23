using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>buton { … }</c>: it matches nothing. Custom elements, which have a dash, are left out.
/// </summary>
[LydiusRule(
    "css/unknown-element-selector",
    FindingKind.Sast,
    "Selector for an element that HTML does not have",
    Severity.Low,
    "buton { … }: it matches nothing. Custom elements, which have a dash, are left out.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4670",
    Group = "Reliability")]
public sealed class UnknownElementSelectorRule() : CssNodeRule("tag_name")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.Parent?.Kind is var kind && !(kind == "pseudo_element_selector" && node.Equals(node.Parent!.NamedChildren.LastOrDefault(c => c.Kind == "tag_name")) && node.StartIndex > node.Parent.StartIndex) && node.Text is { Length: > 0 } name && char.IsAsciiLetter(name[0]) && !name.Contains('-', StringComparison.Ordinal) && !CssNames.Elements.Contains(name) && !node.Tree.Text.AsSpan(node.EndIndex).StartsWith("|", StringComparison.Ordinal) && !node.Tree.Text.AsSpan(0, node.StartIndex).EndsWith("|", StringComparison.Ordinal) && !node.Tree.Text.AsSpan(node.EndIndex).StartsWith("=", StringComparison.Ordinal) && !node.Ancestors().Any(a => a.IsError || a.Kind is "arguments" or "namespace_selector") && node.Ancestors().Any(a => a.Kind == "selectors") && !node.Tree.Text.AsSpan(0, node.StartIndex).TrimEnd().EndsWith("::", StringComparison.Ordinal) && Css.IsPlain(node.Tree) ? At(node, $"HTML has no <{name}>, so this matches nothing.") : null;
}
