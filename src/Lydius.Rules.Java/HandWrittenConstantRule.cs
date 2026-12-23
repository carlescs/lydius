using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>3.14159</c> and <c>2.71828</c>, which <c>Math.PI</c> and <c>Math.E</c> give exactly.
/// </summary>
[LydiusRule(
    "java/hand-written-constant",
    FindingKind.Sast,
    "Mathematical constant written out",
    Severity.Low,
    "3.14159 and 2.71828, which Math.PI and Math.E give exactly.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9133",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class HandWrittenConstantRule() : JavaNodeRule("decimal_floating_point_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Text.TrimEnd('d', 'D', 'f', 'F') is var text && (text.StartsWith("3.1415", StringComparison.Ordinal) || text == "3.14" || text.StartsWith("2.7182", StringComparison.Ordinal)))
        {
            return At(node, $"Use Math.{(text[0] == '3' ? "PI" : "E")}.");
        }

        return null;
    }
}
