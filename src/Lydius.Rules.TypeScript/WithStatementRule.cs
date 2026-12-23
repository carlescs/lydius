using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>with (object) { … }</c>: nobody can tell which names come from the object. Strict mode rejects it.
/// </summary>
[LydiusRule(
    "typescript/with-statement",
    FindingKind.Sast,
    "with statement",
    Severity.Medium,
    "with (object) { … }: nobody can tell which names come from the object. Strict mode rejects it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1321",
    Group = "Reliability")]
public sealed class WithStatementRule() : TypeScriptNodeRule("with_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        At(node, "Name the object where it is used; strict mode and modules reject with.");
}
