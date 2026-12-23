using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Array(a, b)</c> and <c>new Array()</c>: <c>new Array(3)</c> means something else.
/// </summary>
[LydiusRule(
    "typescript/array-constructor",
    FindingKind.Sast,
    "Array created with new Array(a, b)",
    Severity.Info,
    "new Array(a, b) and new Array(): new Array(3) means something else.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1528",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ArrayConstructorRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("constructor")?.Text == "Array" && Ts.Args(node).Count != 1 && node.Field("type_arguments") is null ? At(node, "Write [ … ].") : null;
}
