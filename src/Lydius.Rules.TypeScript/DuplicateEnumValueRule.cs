using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Enum members with the same literal.
/// </summary>
[LydiusRule(
    "typescript/duplicate-enum-value",
    FindingKind.Sast,
    "Two enum members with the same value",
    Severity.Medium,
    "Enum members with the same literal.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6578",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class DuplicateEnumValueRule() : TypeScriptNodeRule("enum_assignment")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("value") is { } value && Ts.IsLiteral(value) && node.Parent!.NamedChildren.TakeWhile(m => !m.Equals(node)).FirstOrDefault(m => m.Kind == "enum_assignment" && m.Field("value")?.Text == value.Text) is { } same ? At(node, $"{same.Field("name")?.Text} has the same value, so nothing tells them apart.") : null;
}
