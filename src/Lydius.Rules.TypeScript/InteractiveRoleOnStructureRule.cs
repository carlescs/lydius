using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Interactive roles on headings, lists' owners, tables or landmarks, and roles such as <c>img</c> or <c>listitem</c>
/// on buttons, links and fields.
/// </summary>
[LydiusRule(
    "typescript/interactive-role-on-structure",
    FindingKind.Sast,
    "Role that does not fit the element",
    Severity.Low,
    "Interactive roles on headings, lists' owners, tables or landmarks, and roles such as img or listitem on buttons, links and fields.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6842",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class InteractiveRoleOnStructureRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Jsx.IsHtml(node) && Jsx.Value(node, "role") is { } role && Aria.IsRole(role))
        {
            if (Jsx.Tag(node) is "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "main" or "article" or "aside" or "footer" or "header" or "p" or "table" or "form" or "img" && Aria.IsInteractiveRole(role) && Jsx.Tag(node) != "table")
            {
                return At(node, $"A {Jsx.Tag(node)} is not something to use. Put a button or link inside.");
            }

            return Jsx.Tag(node) is "button" or "input" or "select" or "textarea" && role is "img" or "listitem" or "heading" or "article" or "banner" or "main" or "navigation" or "none" or "presentation" or "paragraph" or "list" ? At(node, $"People use this element, but it is announced as {role}. Remove the role.") : null;
        }

        return null;
    }
}
