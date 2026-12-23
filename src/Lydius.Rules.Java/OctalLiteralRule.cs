using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>010</c>, which is 8.
/// </summary>
[LydiusRule(
    "java/octal-literal",
    FindingKind.Sast,
    "Octal number",
    Severity.Medium,
    "010, which is 8.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1314",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class OctalLiteralRule() : JavaNodeRule("octal_integer_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text.TrimEnd('l', 'L').TrimStart('0').Length > 0 && node.Text.Length > 1 ? At(node, "The zero makes this octal. Remove it, or write 0x or 0b.") : null;
}
