using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// CSS has only <c>/* */</c>: after <c>//</c> browsers skip the next declaration or rule.
/// </summary>
[LydiusRule(
    "css/line-comment",
    FindingKind.Sast,
    "Comment with //",
    Severity.Medium,
    "CSS has only /* */: after // browsers skip the next declaration or rule.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4668",
    Group = "Reliability")]
public sealed partial class LineCommentRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return Css.IsPlain(tree) && LineComment().Match(Css.Blanked(tree.Text)) is { Success: true } match
            ? [new WebRuleMatch(Css.NodeAt(tree, match.Index), "CSS has no such comments: browsers skip what comes next. Write /* */.")] : [];
    }
    [GeneratedRegex(@"(?<=^[ \t]*|[;{}][ \t]*)//(?!/*\s*$)", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex LineComment();
}
