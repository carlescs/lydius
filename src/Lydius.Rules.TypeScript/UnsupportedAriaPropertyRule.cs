using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Attributes such as <c>aria-checked</c> or <c>aria-selected</c> on JSX elements whose role does not have them, and
/// ARIA on <c>meta</c>, <c>script</c>, <c>style</c>, <c>html</c>.
/// </summary>
[LydiusRule(
    "typescript/unsupported-aria-property",
    FindingKind.Sast,
    "ARIA attribute that the role does not support",
    Severity.Low,
    "Attributes such as aria-checked or aria-selected on JSX elements whose role does not have them, and ARIA on meta, script, style, html.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6811",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class UnsupportedAriaPropertyRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (!Jsx.IsHtml(node))
        {
            return null;
        }

        var names = node.Fields("attribute").Where(a => a.Kind == "jsx_attribute").Select(a => a.NamedChildren.First().Text).Where(n => n.StartsWith("aria-", StringComparison.Ordinal) || n == "role").ToList();
        if (Jsx.Tag(node) is "meta" or "script" or "style" or "title" or "base" or "head")
        {
            return names.Count > 0 ? At(node, $"{names[0]} does nothing on this element. Remove it.") : null;
        }

        var role = Jsx.Attribute(node, "role") is not null ? Jsx.Value(node, "role") : Aria.ImplicitRole(Jsx.Tag(node));
        return role is not null && names.Find(n => !Aria.Supports(role, n)) is { } unsupported ? At(node, $"{unsupported} means nothing for the role {role}. Remove it, or give the element the right role.") : null;
    }
}
