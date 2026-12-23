using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>switch</c> inside another.
/// </summary>
[LydiusRule(
    "java/nested-switch",
    FindingKind.Sast,
    "switch in a switch",
    Severity.Low,
    "switch inside another.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1821",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NestedSwitchRule() : JavaNodeRule("switch_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Ancestors().TakeWhile(a => a.Kind is not ("method_declaration" or "lambda_expression" or "class_body")).Any(a => a.Kind == "switch_expression") ? At(node, "Move the inner one to a method.") : null;
}
