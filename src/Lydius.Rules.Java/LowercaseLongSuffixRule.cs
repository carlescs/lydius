using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>10l</c>, which looks like 101.
/// </summary>
[LydiusRule(
    "java/lowercase-long-suffix",
    FindingKind.Sast,
    "Long number with a small l",
    Severity.Low,
    "10l, which looks like 101.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-818",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LowercaseLongSuffixRule() : JavaNodeRule("decimal_integer_literal", "hex_integer_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text.EndsWith('l') ? At(node, "It looks like a 1. Write L.") : null;
}
