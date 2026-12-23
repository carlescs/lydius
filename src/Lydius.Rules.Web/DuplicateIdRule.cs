using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Two elements of a page with the same <c>id</c>: labels, links and scripts only find the first (templates, which
/// can leave parts out, are not checked).
/// </summary>
[LydiusRule(
    "html/duplicate-id",
    FindingKind.Sast,
    "Id used twice",
    Severity.Medium,
    "Two elements of a page with the same id: labels, links and scripts only find the first (templates, which can leave parts out, are not checked).",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-7930",
    Group = "Reliability")]
public sealed class DuplicateIdRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        if (!Html.IsPage(tree) || Html.IsTemplate(tree))
        {
            return [];
        }

        return tree.Elements()
            .Where(e => e.Value("id") is { Length: > 0 } && !e.Ancestors().Any(a => a.TagName is "template" or "svg"))
            .GroupBy(e => e.Value("id")!, StringComparer.Ordinal)
            .SelectMany(g => g.Skip(1).Select(e => new WebRuleMatch(e.Tag, $"The id {g.Key} is already on line {g.First().Tag.StartLine}. Labels, links and scripts only find that one.")));
    }
}
