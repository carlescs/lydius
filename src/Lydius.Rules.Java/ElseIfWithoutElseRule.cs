using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Chains of <c>else if</c> that do not end with <c>else</c>.
/// </summary>
[LydiusRule(
    "java/else-if-without-else",
    FindingKind.Sast,
    "else if without else",
    Severity.Info,
    "Chains of else if that do not end with else.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-126",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ElseIfWithoutElseRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "if_statement" } parent && node.Equals(parent.Field("alternative")) && node.Field("alternative") is null ? At(node, "Say in an else what happens otherwise, even if only in a comment.") : null;
}
