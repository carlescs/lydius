using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if … else if</c> chains that end without an <c>else</c>.
/// </summary>
[LydiusRule(
    "typescript/else-if-without-else",
    FindingKind.Sast,
    "else if chain without else",
    Severity.Info,
    "if … else if chains that end without an else.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-126",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ElseIfWithoutElseRule() : TypeScriptNodeRule("if_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind == "else_clause" && node.Field("alternative") is null ? At(node, "Add an else for when no condition holds, if only to say nothing is to be done.") : null;
}
