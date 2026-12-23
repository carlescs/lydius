using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>;;</c>.
/// </summary>
[LydiusRule(
    "css/extra-semicolon",
    FindingKind.Sast,
    "Extra semicolon",
    Severity.Info,
    ";;.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-1116",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed partial class ExtraSemicolonRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return Extra().Matches(Css.Blanked(tree.Text)).Select(m => new WebRuleMatch(Css.NodeAt(tree, m.Index), "One semicolon is enough."));
    }
    [GeneratedRegex(@"(?<=;)\s*;", RegexOptions.CultureInvariant)]
    private static partial Regex Extra();
}
