using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Numbers of seven digits or more without <c>_</c>: <c>1000000</c> or <c>10000000</c>?
/// </summary>
[LydiusRule(
    "typescript/number-without-separators",
    FindingKind.Sast,
    "Large number without separators",
    Severity.Info,
    "Numbers of seven digits or more without _: 1000000 or 10000000?",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7749",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NumberWithoutSeparatorsRule() : TypeScriptNodeRule("number")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Text.Length > 6 && node.Text.All(char.IsAsciiDigit) ? At(node, "Group the digits: 1_000_000.") : null;
}
