using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>case 1 || 2:</c> only compares with the first value; <c>case 1, 2:</c> with the last.
/// </summary>
[LydiusRule(
    "typescript/several-values-in-case",
    FindingKind.Sast,
    "case with several values joined by || or a comma",
    Severity.High,
    "case 1 || 2: only compares with the first value; case 1, 2: with the last.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3616",
    Group = "Reliability")]
public sealed class SeveralValuesInCaseRule() : TypeScriptNodeRule("switch_case")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("value") is { } value && Ts.Inner(value) is { } inner && (inner.Kind == "sequence_expression" || inner.Kind == "binary_expression" && Ts.Op(inner) == "||" && node.Parent?.Parent?.Field("value") is { } subject && Ts.Inner(subject).Kind != "true")
            ? At(value, "This compares with one of the values only. Write a case for each.")
            : null;
}
