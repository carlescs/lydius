using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Comments with <c>TODO</c> or <c>FIXME</c>: everybody who opens the page can read them.
/// </summary>
[LydiusRule(
    "html/todo-comment",
    FindingKind.Sast,
    "TODO or FIXME comment",
    Severity.Info,
    "Comments with TODO or FIXME: everybody who opens the page can read them.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-1134",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed partial class TodoCommentRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Nodes("comment").Where(c => Word().IsMatch(c.Text)).Select(c => new WebRuleMatch(c, "This is left. Do it, or make an issue of it."));
    }

    [GeneratedRegex(@"\b(?:TODO|FIXME)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Word();
}
