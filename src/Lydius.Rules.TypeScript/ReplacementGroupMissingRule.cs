using System.Globalization;
using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>$2</c> or <c>$&lt;name&gt;</c> in the replacement text of a regex without that group.
/// </summary>
[LydiusRule(
    "typescript/replacement-group-missing",
    FindingKind.Sast,
    "Replacement for a group that does not exist",
    Severity.Medium,
    "$2 or $<name> in the replacement text of a regex without that group.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6328",
    Group = "Regular expressions")]
public sealed class ReplacementGroupMissingRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is not ("replace" or "replaceAll") || Ts.Args(node) is not [{ } search, { } replacement] || TsSyntaxTree.StringValue(replacement) is not { } text || Regexes.Of(search) is not { } regex || RegexLint.Groups(Regexes.Pattern(regex)!) is not { } groups)
        {
            return null;
        }

        foreach (Match match in Reference.Matches(text))
        {
            var isMissing = match.Groups[1].Success
                ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) > groups.Count && int.Parse(match.Groups[1].Value[..1], CultureInfo.InvariantCulture) > groups.Count
                : match.Groups[2].Success && groups.Names.Count > 0 && !groups.Names.Contains(match.Groups[2].Value);
            if (isMissing)
            {
                return At(replacement, $"The regex has no group {match.Value}, so this text stays as it is.");
            }
        }

        return null;
    }

    private static readonly Regex Reference = new(@"\$\$|\$([1-9]\d?)|\$<(\w+)>", RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(1));
}
