using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX elements with <c>accessKey</c>, which takes keys that screen readers and browsers use.
/// </summary>
[LydiusRule(
    "typescript/access-key",
    FindingKind.Sast,
    "accessKey",
    Severity.Info,
    "JSX elements with accessKey, which takes keys that screen readers and browsers use.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6846",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AccessKeyRule() : TypeScriptNodeRule("jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text == "accessKey" ? At(node, "This takes a key from screen readers and browsers. Remove it.") : null;
}
