using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>{{ value|safe }}</c>, <c>{% autoescape false %}</c>, <c>{{{ value }}}</c> and <c>&lt;%- value %&gt;</c>: a
/// value of a user can add a script.
/// </summary>
[LydiusRule(
    "html/auto-escape-disabled",
    FindingKind.Sast,
    "Template that writes a value as HTML",
    Severity.Medium,
    "{{ value|safe }}, {% autoescape false %}, {{{ value }}} and <%- value %>: a value of a user can add a script.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-5247",
    Group = "Injection",
    IsSecurityHotspot = true)]
public sealed partial class AutoEscapeDisabledRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return Unescaped().Matches(tree.Text)
            .Select(m => Css.NodeAt(tree, m.Index))
            .Where(n => !n.Ancestors().Prepend(n).Any(a => a.Kind is "comment" or "script_element" or "style_element"))
            .Select(n => new WebRuleMatch(n, "A value of a user can add a script here. Let the template escape it."));
    }

    [GeneratedRegex(@"\{\{(?![^{}\n]*\btojson\b)[^{}\n]{1,200}\|\s*(?:safe|raw)\s*\}\}|\{%-?\s*autoescape\s+(?:false|off)\b|\{\{\{[^{}\n]{1,200}\}\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex Unescaped();
}
