using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>default</c> that is neither the first nor the last case.
/// </summary>
[LydiusRule(
    "typescript/default-case-in-the-middle",
    FindingKind.Sast,
    "default between the other cases",
    Severity.Low,
    "default that is neither the first nor the last case.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4524",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DefaultCaseInTheMiddleRule() : TypeScriptNodeRule("switch_default")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.NamedChildren.Where(c => c.Kind is "switch_case" or "switch_default").ToList() is { } cases && cases.FindIndex(c => c.Equals(node)) is > 0 and var index && index < cases.Count - 1 ? At(node, "Readers look for default at the end. Move it there.") : null;
}
