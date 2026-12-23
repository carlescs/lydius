using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;T extends unknown&gt;</c>: every type does.
/// </summary>
[LydiusRule(
    "typescript/pointless-type-constraint",
    FindingKind.Sast,
    "Type parameter that extends any or unknown",
    Severity.Info,
    "<T extends unknown>: every type does.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6569",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class PointlessTypeConstraintRule() : TypeScriptNodeRule("type_parameter")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("constraint")?.NamedChildren.FirstOrDefault()?.Text is "any" or "unknown" && node.Tree.Dialect != TsDialect.Tsx ? At(node, "Every type extends this. Leave it out.") : null;
}
