using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>object.__proto__</c>, an old way to reach the prototype.
/// </summary>
[LydiusRule(
    "typescript/proto-property",
    FindingKind.Sast,
    "__proto__",
    Severity.Low,
    "object.__proto__, an old way to reach the prototype.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6654",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ProtoPropertyRule() : TypeScriptNodeRule("member_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("property")?.Text == "__proto__" ? At(node, "Use Object.getPrototypeOf() or setPrototypeOf().") : null;
}
