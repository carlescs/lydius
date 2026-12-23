using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[1, , 2]</c>: a comma too many leaves an empty element.
/// </summary>
[LydiusRule(
    "typescript/sparse-array",
    FindingKind.Sast,
    "Array with a hole",
    Severity.Medium,
    "[1, , 2]: a comma too many leaves an empty element.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4140",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class SparseArrayRule() : TypeScriptNodeRule("array")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.Where(c => c.Kind != "comment").ToList() is { } parts && parts.Zip(parts.Skip(1)).FirstOrDefault(p => p.Second.Kind == "," && p.First.Kind is "," or "[") is { First: not null } ? At(node, "One comma too many leaves an empty element. Remove it, or write undefined.") : null;
}
