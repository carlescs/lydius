using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Enum members set by a call or variable (bit operations between literals are left out).
/// </summary>
[LydiusRule(
    "typescript/computed-enum-member",
    FindingKind.Sast,
    "Enum member with a computed value",
    Severity.Low,
    "Enum members set by a call or variable (bit operations between literals are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6550",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ComputedEnumMemberRule() : TypeScriptNodeRule("enum_assignment")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("value") is { } value && (value.Kind is "call_expression" or "identifier" or "member_expression" || value.Descendants("call_expression").Any()) ? At(value, "Readers and the compiler cannot tell the value. Write a literal.") : null;
}
