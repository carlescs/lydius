using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>switch</c> statements on values without a <c>default</c>.
/// </summary>
[LydiusRule(
    "java/switch-without-default",
    FindingKind.Sast,
    "switch without default",
    Severity.Low,
    "switch statements on values without a default.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-131",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SwitchWithoutDefaultRule() : JavaNodeRule("switch_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind is "block" or "switch_block_statement_group" && node.Field("body") is { } body && !body.Descendants("switch_label").Any(l => l.Text.StartsWith("default", StringComparison.Ordinal) || l.Text.Contains("default", StringComparison.Ordinal) || !l.NamedChildren.Any()) ? At(node, "Say what happens for other values, even if only that it is an error.") : null;
}
