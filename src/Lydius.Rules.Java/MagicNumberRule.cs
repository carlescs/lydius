using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean.
/// </summary>
[LydiusRule(
    "java/magic-number",
    FindingKind.Sast,
    "Number without a name",
    Severity.Info,
    "Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-109",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MagicNumberRule() : JavaNodeRule("decimal_integer_literal", "decimal_floating_point_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text is not ("0" or "1" or "2" or "10" or "100" or "0L" or "1L" or "0.0" or "1.0") && node.Parent?.Kind is "binary_expression" or "argument_list" or "return_statement" && !J.IsInTest(node) && J.Method(node) is { } method && method.Field("name")?.Text != "hashCode" ? At(node, $"What is {node.Text}? Give it a name.") : null;
}
