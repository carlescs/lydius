using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;a&gt;</c> with <c>onClick</c> and no address, or with <c>#</c> or <c>javascript:</c> as the address.
/// </summary>
[LydiusRule(
    "typescript/link-as-button",
    FindingKind.Sast,
    "Link used as a button",
    Severity.Low,
    "JSX <a> with onClick and no address, or with # or javascript: as the address.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6844",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class LinkAsButtonRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "a" && !Jsx.HasSpread(node) && Jsx.Attribute(node, "onClick") is not null && Jsx.Attribute(node, "role") is null && (Jsx.Attribute(node, "href") is null || Jsx.Value(node, "href") is { } href && (href is "#" or "" || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))) ? At(node, "This goes nowhere. Use a button.") : null;
}
