using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Comments that hold elements instead of an explanation.
/// </summary>
[LydiusRule(
    "html/commented-out-code",
    FindingKind.Sast,
    "Commented-out code",
    Severity.Low,
    "Comments that hold elements instead of an explanation.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/HTML/Comments",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed partial class CommentedOutCodeRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Nodes("comment").Where(c => Code().IsMatch(c.Text)).Select(c => new WebRuleMatch(c, "Everybody who opens the page can read it. Remove it: version control remembers."));
    }

    [GeneratedRegex(@"^<!--\s*<(?:[a-z][\w-]*(?:\s[^>]*)?/?>|/[a-z][\w-]*>\s*$)(?:.*>)?\s*-->$", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Code();
}
