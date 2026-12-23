using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>role</c> attributes with a role that WAI-ARIA does not define.
/// </summary>
[LydiusRule(
    "typescript/invalid-aria-role",
    FindingKind.Sast,
    "Unknown ARIA role",
    Severity.Low,
    "JSX role attributes with a role that WAI-ARIA does not define.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6821",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class InvalidAriaRoleRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && Jsx.Value(node, "role") is { Length: > 0 } role && !role.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(Aria.IsRole) ? At(Jsx.Attribute(node, "role")!, $"\"{role}\" is not a WAI-ARIA role, so browsers ignore it.") : null;
}
