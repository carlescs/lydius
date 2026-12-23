using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>aria-*</c> attributes in JSX that WAI-ARIA does not define, or with a value it does not allow.
/// </summary>
[LydiusRule(
    "typescript/invalid-aria-value",
    FindingKind.Sast,
    "ARIA attribute with a wrong value or name",
    Severity.Low,
    "aria-* attributes in JSX that WAI-ARIA does not define, or with a value it does not allow.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6793",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class InvalidAriaValueRule() : TypeScriptNodeRule("jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.NamedChildren.FirstOrDefault()?.Text is { } name && name.StartsWith("aria-", StringComparison.Ordinal) && node.Parent is { } element && Jsx.IsHtml(element))
        {
            if (!Aria.IsAttribute(name))
            {
                return At(node, $"{name} is not a WAI-ARIA attribute. Check the spelling.");
            }

            return Jsx.Value(element, name) is { } value && !Aria.IsValue(name, value) ? At(node, $"{name} does not accept \"{value}\".") : null;
        }

        return null;
    }
}
