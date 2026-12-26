using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// if true and if false, often left from trying something out.
/// </summary>
[LydiusRule(
    "go/constant-condition",
    FindingKind.Sast,
    "if with a constant",
    Severity.Medium,
    "if true and if false, often left from trying something out.",
    HelpUri = "https://cwe.mitre.org/data/definitions/570.html",
    Group = "Reliability")]
public sealed class ConstantConditionRule() : GoNodeRule("if_statement")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Field("condition") is { } condition && G.Inner(condition) is { Kind: "true" or "false" } value ? At(condition, value.Kind == "true" ? "This always runs. Remove the if." : "This never runs. Remove it.") : null;
}
