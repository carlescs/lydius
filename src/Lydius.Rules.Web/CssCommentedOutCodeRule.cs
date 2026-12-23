using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Comments that hold rules or declarations instead of an explanation.
/// </summary>
[LydiusRule(
    "css/commented-out-code",
    FindingKind.Sast,
    "Commented-out code",
    Severity.Low,
    "Comments that hold rules or declarations instead of an explanation.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-125",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed partial class CssCommentedOutCodeRule() : CssNodeRule("comment")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.Text.Length > 4 && !node.Text.StartsWith("/**", StringComparison.Ordinal) && !node.Text.Contains("rtl:", StringComparison.Ordinal) && Code().IsMatch(node.Text[2..^2].Trim()) ? At(node, "Version control remembers old code. Remove it.") : null;

    [GeneratedRegex(@"^(?:[a-z-]+\s*:\s*[^;:{}\n]+;\s*)+$|^[.#@:\w][^{};]*\{(?:\s*[a-z-]+\s*:[^;{}]+;?)+\s*\}$", RegexOptions.CultureInvariant)]
    private static partial Regex Code();
}
