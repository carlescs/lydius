using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Numbers of six digits or more without <c>_</c>, and ones with groups of different sizes.
/// </summary>
[LydiusRule(
    "java/long-number-without-underscores",
    FindingKind.Sast,
    "Long number that is hard to read",
    Severity.Info,
    "Numbers of six digits or more without _, and ones with groups of different sizes.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2148",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LongNumberWithoutUnderscoresRule() : JavaNodeRule("decimal_integer_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text.TrimEnd('l', 'L') is var digits && (digits.Length > 5 && !digits.Contains('_', StringComparison.Ordinal) || digits.Split('_') is { Length: > 2 } groups && groups.Skip(1).Select(g => g.Length).Distinct().Count() > 1) && node.Ancestors().All(a => a.Field("name")?.Text != "serialVersionUID") ? At(node, "Write groups of three digits: 1_000_000.") : null;
}
