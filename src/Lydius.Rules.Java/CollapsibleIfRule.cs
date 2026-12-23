using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// An <c>if</c> without <c>else</c> whose only statement is another one.
/// </summary>
[LydiusRule(
    "java/collapsible-if",
    FindingKind.Sast,
    "Nested if that could be one",
    Severity.Low,
    "An if without else whose only statement is another one.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1066",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CollapsibleIfRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("alternative") is null && J.Only(node.Field("consequence")) is { Kind: "if_statement" } inner && inner.Field("alternative") is null && !J.HasComment(node.Field("consequence")!) && !(node.Parent?.Kind == "if_statement" && node.Equals(node.Parent.Field("alternative"))) && !IsPattern(node) ? At(inner, "Join the two conditions with &&.") : null;

    private static bool IsPattern(JavaNode node) => node.Field("condition")!.Text.Length + (J.Only(node.Field("consequence"))!.Field("condition")?.Text.Length ?? 0) > 140;
}
