using System.Globalization;
using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>:nth-child(0)</c> and <c>:nth-child(-2n)</c>: elements count from 1.
/// </summary>
[LydiusRule(
    "css/unmatchable-nth",
    FindingKind.Sast,
    "Position that no element has",
    Severity.Medium,
    ":nth-child(0) and :nth-child(-2n): elements count from 1.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8774",
    Group = "Reliability")]
public sealed partial class UnmatchableNthRule() : CssNodeRule("class_name")
{
    protected override WebRuleMatch? Check(WebNode node)
    {
        if (node.Text.StartsWith("nth-", StringComparison.OrdinalIgnoreCase) && node.Parent is { } selector && Formula().Match(selector.Text[Math.Max(0, node.EndIndex - selector.StartIndex)..]) is { Success: true } match && Step(match.Groups[1]) <= 0 && (match.Groups[2].Success ? int.Parse(match.Groups[2].Value.Replace(" ", string.Empty, StringComparison.Ordinal), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) : 0) <= 0)
        {
            return At(node, "Elements count from 1, so this matches nothing.");
        }

        return null;
    }

    private static int Step(Group group) => !group.Success ? 0 : group.Value switch { "" or "+" => 1, "-" => -1, var number => int.Parse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) };

    [GeneratedRegex(@"^\(\s*(?:([+-]?\d{0,6})n)?\s*((?:[+-]\s*)?\d{1,6})?\s*\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Formula();
}
