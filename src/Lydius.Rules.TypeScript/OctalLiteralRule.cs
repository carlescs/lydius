using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>010</c> is 8, and <c>'\101'</c> is <c>A</c>; strict mode rejects both.
/// </summary>
[LydiusRule(
    "typescript/octal-literal",
    FindingKind.Sast,
    "Octal number or escape written the old way",
    Severity.Medium,
    "010 is 8, and '\\101' is A; strict mode rejects both.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1314",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class OctalLiteralRule() : TypeScriptNodeRule("number", "escape_sequence")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "number")
        {
            return node.Text is ['0', >= '0' and <= '9', ..] && node.Text.All(char.IsAsciiDigit) ? At(node, "The leading 0 makes this octal. Write 0o, or leave it out.") : null;
        }

        return node.Text is ['\\', >= '1' and <= '7', ..] or ['\\', '0', >= '0' and <= '7', ..] && node.Parent?.Kind == "string" ? At(node, "Octal escapes are not allowed in modules. Write \\x or \\u.") : null;
    }
}
