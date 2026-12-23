using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean.
/// </summary>
[LydiusRule(
    "typescript/magic-number",
    FindingKind.Sast,
    "Number without a name",
    Severity.Info,
    "Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-109",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MagicNumberRule() : TypeScriptNodeRule("number")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Text is not ("0" or "1" or "2" or "10" or "100") && node.Parent is { } parent && (parent.Kind == "binary_expression" || parent.Kind is "return_statement" or "arguments") && !Ts.IsInTest(node) ? At(node, $"What is {node.Text}? Give it a name.") : null;
}
