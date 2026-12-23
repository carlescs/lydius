using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>'\d'</c> and <c>/\-/</c>: the character is the same without it, or a <c>\\</c> was meant.
/// </summary>
[LydiusRule(
    "typescript/useless-escape",
    FindingKind.Sast,
    "Backslash that does nothing",
    Severity.Info,
    "'\\d' and /\\-/: the character is the same without it, or a \\\\ was meant.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6535",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessEscapeRule() : TypeScriptNodeRule("escape_sequence", "regex")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "escape_sequence")
        {
            return node.Parent?.Kind == "string" && node.Text is ['\\', var c] && c is not ('\\' or 'n' or 'r' or 'v' or 't' or 'b' or 'f' or 'u' or 'x' or '\n' or '\r' or '\'' or '"' or '\u2028' or '\u2029') && !char.IsAsciiDigit(c) ? At(node, $"This is just {c}. Remove the backslash, or write two.") : null;
        }

        return node.Field("pattern")?.Text is { } pattern && Useless.Match(pattern) is { Success: true } match ? At(node, $"{match.Value[^2..]} is just {match.Value[^1]}. Remove the backslash.") : null;
    }

    private static readonly Regex Useless = new(@"^(?:[^\\]|\\[^\s""'`#%&,:;<=>@_~!])*?\\[""'`#%&,:;<=>@_~!]", RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(1));
}
