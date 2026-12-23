using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>(await f()).data</c>: easy to misread. Destructure, or use a variable.
/// </summary>
[LydiusRule(
    "typescript/member-of-await",
    FindingKind.Sast,
    "Property read straight from an await",
    Severity.Info,
    "(await f()).data: easy to misread. Destructure, or use a variable.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7730",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MemberOfAwaitRule() : TypeScriptNodeRule("member_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("object") is { Kind: "parenthesized_expression" } value && Ts.Inner(value).Kind == "await_expression" ? At(node, "Use const { … } = await …, or a variable.") : null;
}
