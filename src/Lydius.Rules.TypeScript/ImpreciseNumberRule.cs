using System.Globalization;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Number literals with more digits than JavaScript keeps, such as <c>9007199254740993</c>.
/// </summary>
[LydiusRule(
    "typescript/imprecise-number",
    FindingKind.Sast,
    "Number too long to be exact",
    Severity.Medium,
    "Number literals with more digits than JavaScript keeps, such as 9007199254740993.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6534",
    Group = "Reliability")]
public sealed class ImpreciseNumberRule() : TypeScriptNodeRule("number")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        IsRounded(node.Text.Replace("_", string.Empty, StringComparison.Ordinal)) ? At(node, "JavaScript rounds this number. Use a BigInt (123n) or a string.") : null;

    private static bool IsRounded(string text) => text.Length >= 16 && text.All(char.IsAsciiDigit) && System.Numerics.BigInteger.Parse(text, CultureInfo.InvariantCulture) is var exact && new System.Numerics.BigInteger((double)exact) != exact;
}
