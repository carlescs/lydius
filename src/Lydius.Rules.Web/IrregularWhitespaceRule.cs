using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// A no-break space or another odd space outside strings and comments: browsers take it for part of a name.
/// </summary>
[LydiusRule(
    "css/irregular-whitespace",
    FindingKind.Sast,
    "Invisible character in the code",
    Severity.Medium,
    "A no-break space or another odd space outside strings and comments: browsers take it for part of a name.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9451",
    Group = "Reliability")]
public sealed partial class IrregularWhitespaceRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return Odd().Match(Css.Blanked(tree.Text)) is { Success: true } match
            ? [new WebRuleMatch(Css.NodeAt(tree, match.Index), $"There is an invisible character here (U+{(int)match.Value[0]:X4}). Write a normal space.")] : [];
    }
    [GeneratedRegex("[\\u000b\\u0085\\u00a0\\u1680\\u180e\\u2000-\\u200b\\u2028\\u2029\\u202f\\u205f\\u3000]|(?<!^)\\ufeff", RegexOptions.CultureInvariant)]
    private static partial Regex Odd();
}
