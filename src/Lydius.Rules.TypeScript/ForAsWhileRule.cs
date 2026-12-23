using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>for (; condition; )</c> is a <c>while</c>.
/// </summary>
[LydiusRule(
    "typescript/for-as-while",
    FindingKind.Sast,
    "for with only a condition",
    Severity.Low,
    "for (; condition; ) is a while.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1264",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ForAsWhileRule() : TypeScriptNodeRule("for_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("initializer") is null or { Kind: "empty_statement" } && node.Field("increment") is null && node.Field("condition") is { Kind: not "empty_statement" } ? At(node, "Write while, which says the same in fewer characters.") : null;
}
